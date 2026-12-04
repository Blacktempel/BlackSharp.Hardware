// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Nzxt
{
    /// <summary>
    /// Reads the five tachometers and controls the five fan outputs of the NZXT Control Hub.
    /// </summary>
    internal sealed class NZXTControlHubDevice : HIDCoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes a known Control Hub interface.
        /// </summary>
        /// <param name="device">The enumerated HID device.</param>
        /// <param name="options">The cooler provider settings.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        internal NZXTControlHubDevice(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "NZXT", "Control Hub", CoolerProtocol.NZXTControlHub, connection)
        {
            Name = "NZXT Control Hub";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies NZXT USB devices.
        /// </summary>
        private const int VendorID = 0x1E71;

        /// <summary>
        /// Identifies the Control Hub, not the older GRID+ controller.
        /// </summary>
        private const int ProductID = 0x2022;

        /// <summary>
        /// Defines the number of independent fan outputs.
        /// </summary>
        private const int FanCount = 5;

        /// <summary>
        /// Defines the shortest complete telemetry report.
        /// </summary>
        private const int MinimumStatusLength = 57;

        /// <summary>
        /// Serializes telemetry and reversible control operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the controls published for the five physical channels.
        /// </summary>
        private readonly CoolerFanControlChannel[] _controls = new CoolerFanControlChannel[FanCount];

        /// <summary>
        /// Stores each channel's initial duty before a write changes it.
        /// </summary>
        private readonly byte?[] _originalDuties = new byte?[FanCount];

        /// <summary>
        /// Tracks channels that still need their original duty restored.
        /// </summary>
        private readonly bool[] _changedChannels = new bool[FanCount];

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (_syncRoot)
            {
                if (InputReportLength < MinimumStatusLength || OutputReportLength < 8
                 || !Connection.TryOpenStream(out var stream))
                {
                    return false;
                }

                int[] speeds;
                byte[] duties;

                using (stream)
                {
                    // These commands enable periodic telemetry; they do not change fan duty or persist configuration.
                    if (!TryWrite(stream, new byte[] { 0x60, 0x02, 0x01, 0xE8, 0x01, 0x01, 0xE8, 0x01 })
                     || !TryWrite(stream, new byte[] { 0x66, 0x01 })
                     || !TryReadStatus(stream, out speeds, out duties))
                    {
                        return false;
                    }
                }

                for (int channel = 0; channel < FanCount; channel++)
                {
                    var number = channel + 1;

                    var fan = AddSensor(HardwareSensorID.FanPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanNumber, number),
                        SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                    AddSensor(HardwareSensorID.DutyPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, number),
                        SensorType.Level, HardwareUnits.Percent);

                    _controls[channel] = AddFanControl(
                        HardwareControlID.ControlPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, number),
                        fan.ID,
                        ControlType.Fan,
                        true,
                        false,
                        Options.EnableFanControlWrites,
                        0,
                        HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));
                }

                ApplyStatus(speeds, duties);
                return true;
            }
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (_syncRoot)
            {
                if (!Connection.TryOpenStream(out var stream))
                {
                    ClearSensorValues();
                    return false;
                }

                using (stream)
                {
                    if (!TryReadStatus(stream, out var speeds, out var duties))
                    {
                        ClearSensorValues();
                        return false;
                    }

                    ApplyStatus(speeds, duties);
                    return true;
                }
            }
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            lock (_syncRoot)
            {
                var channel = Array.IndexOf(_controls, control);

                if (channel < 0 || control == null || !control.CanSetManualDuty
                 || !_originalDuties[channel].HasValue)
                {
                    return false;
                }

                var duty = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);

                if (!TryWrite(CreateDutyReport(channel, duty)))
                {
                    return false;
                }

                _changedChannels[channel] = true;

                control.CurrentDutyPercent = duty;
                control.CurrentMode        = FanControlMode.ManualDuty;

                SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (channel + 1), duty);

                return true;
            }
        }

        /// <summary>
        /// Accepts only the published Control Hub USB identity.
        /// </summary>
        /// <param name="device">The enumerated HID interface.</param>
        /// <returns>Whether the interface belongs to a Control Hub.</returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null && device.VendorID == VendorID && device.ProductID == ProductID
                && (!device.InterfaceNumber.HasValue || device.InterfaceNumber.Value == 0);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Validates the status report. Decodes fan speed and duty for five channels.
        /// </summary>
        /// <param name="report">The HID input report.</param>
        /// <param name="speeds">The measured fan speeds in RPM.</param>
        /// <param name="duties">The current fan duty percentages.</param>
        /// <returns>Whether the report is complete and plausible.</returns>
        internal static bool TryDecodeStatus(byte[] report, out int[] speeds, out byte[] duties)
        {
            speeds = null;
            duties = null;

            if (report == null || report.Length < MinimumStatusLength
             || report[0] != 0x67 || report[1] != 0x02)
            {
                return false;
            }

            var parsedSpeeds = new int [FanCount];
            var parsedDuties = new byte[FanCount];

            for (int channel = 0; channel < FanCount; ++channel)
            {
                var speedOffset = 24 + channel * 2;
                var speed       = report[speedOffset] | report[speedOffset + 1] << 8;
                var duty        = report[40 + channel];

                if (speed > 10000 || duty > 100 || report[16 + channel] > 2)
                {
                    return false;
                }

                parsedSpeeds[channel] = speed;
                parsedDuties[channel] = duty;
            }

            speeds = parsedSpeeds;
            duties = parsedDuties;

            return true;
        }

        /// <summary>
        /// Builds a fixed-duty command addressed to exactly one fan channel.
        /// </summary>
        /// <param name="channel">The zero-based physical channel.</param>
        /// <param name="duty">The target duty percentage.</param>
        /// <returns>The command prefix to write as one HID report.</returns>
        internal static byte[] CreateDutyReport(int channel, byte duty)
        {
            if (channel < 0 || channel >= FanCount || duty > 100)
            {
                throw new ArgumentOutOfRangeException(channel < 0 || channel >= FanCount ? nameof(channel) : nameof(duty));
            }

            var report = new byte[8];
            report[0          ] = 0x62;
            report[1          ] = 0x01;
            report[2          ] = (byte)(1 << channel);
            report[3 + channel] = duty;

            return report;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads until a matching status report arrives, ignoring unrelated HID messages.
        /// </summary>
        /// <param name="stream">The opened HID stream.</param>
        /// <param name="speeds">The measured fan speeds.</param>
        /// <param name="duties">The current fan duties.</param>
        /// <returns>Whether a valid status was received.</returns>
        private bool TryReadStatus(Stream stream, out int[] speeds, out byte[] duties)
        {
            speeds = null;
            duties = null;

            // The Control Hub may send unrelated telemetry, so we retry until a valid report is decoded.
            for (int attempt = 0; attempt < 12; ++attempt)
            {
                if (!TryReadInput(stream, MinimumStatusLength, out var report))
                {
                    return false;
                }

                if (TryDecodeStatus(report, out speeds, out duties))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies one validated telemetry sample to every registered channel.
        /// </summary>
        /// <param name="speeds">The measured fan speeds.</param>
        /// <param name="duties">The reported duty percentages.</param>
        private void ApplyStatus(int[] speeds, byte[] duties)
        {
            for (int channel = 0; channel < FanCount; ++channel)
            {
                var number = channel + 1;

                SetSensorValue(HardwareSensorID.FanPrefix  + "Fan" + number, speeds[channel]);
                SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + number, duties[channel]);

                _controls[channel].CurrentDutyPercent = duties[channel];
                _controls[channel].CurrentMode        = FanControlMode.ManualDuty;
            }
        }

        #endregion

        #region Interface Implementations

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            lock (_syncRoot)
            {
                var channel = Array.IndexOf(_controls, control);

                if (channel < 0 || control == null || !control.CanWrite)
                {
                    return false;
                }

                if (_originalDuties[channel].HasValue)
                {
                    return true;
                }

                if (!Connection.TryOpenStream(out var stream))
                {
                    return false;
                }

                using (stream)
                {
                    if (!TryReadStatus(stream, out _, out var duties))
                    {
                        return false;
                    }

                    _originalDuties[channel] = duties[channel];
                    return true;
                }
            }
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            lock (_syncRoot)
            {
                bool success = true;

                for (int channel = 0; channel < FanCount; ++channel)
                {
                    if (!_changedChannels[channel])
                    {
                        continue;
                    }

                    if (!_originalDuties[channel].HasValue
                     || !TryWrite(CreateDutyReport(channel, _originalDuties[channel].Value)))
                    {
                        success = false;
                        continue;
                    }

                    _changedChannels[channel] = false;
                    _controls[channel].CurrentDutyPercent = _originalDuties[channel].Value;

                    SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (channel + 1), _originalDuties[channel].Value);
                }

                return success;
            }
        }

        #endregion
    }
}
