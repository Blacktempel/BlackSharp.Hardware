// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Thermaltake
{
    /// <summary>
    /// Reads and controls fan ports on known Thermaltake Riing Plus controllers.
    /// </summary>
    internal sealed class ThermaltakeRiingPlusDevice : HIDCoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes a Riing Plus HID interface.
        /// </summary>
        /// <param name="device">The enumerated HID device.</param>
        /// <param name="options">The cooler provider options.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        internal ThermaltakeRiingPlusDevice(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "Thermaltake", "Riing Plus Controller", CoolerProtocol.ThermaltakeRiingPlus, connection)
        {
            Name = "Thermaltake Riing Plus Controller";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies Thermaltake USB controllers.
        /// </summary>
        private const int VendorID = 0x264A;

        /// <summary>
        /// Identifies the first supported Riing Plus product.
        /// </summary>
        private const int FirstProductID = 0x1FA5;

        /// <summary>
        /// Identifies the last supported Riing Plus product.
        /// </summary>
        private const int LastProductID = 0x1FB5;

        /// <summary>
        /// Requests and identifies a fan-data response.
        /// </summary>
        private const byte ReadFanDataCommand = 0x33;

        /// <summary>
        /// Requests and identifies a duty-setting response.
        /// </summary>
        private const byte SetFanDutyCommand = 0x32;

        /// <summary>
        /// Selects the controller's fan-data command group.
        /// </summary>
        private const byte FanCommandGroup = 0x51;

        /// <summary>
        /// Defines the five physical output ports.
        /// </summary>
        private const int PortCount = 5;

        /// <summary>
        /// Serializes HID requests and reversible speed changes.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the controls published for all five ports.
        /// </summary>
        private readonly CoolerFanControlChannel[] _controls = new CoolerFanControlChannel[PortCount];

        /// <summary>
        /// Stores each reported duty before it is changed.
        /// </summary>
        private readonly byte?[] _originalDuties = new byte?[PortCount];

        /// <summary>
        /// Tracks control writes that still require restoration.
        /// </summary>
        private readonly bool[] _changedPorts = new bool[PortCount];

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (_syncRoot)
            {
                var speeds = new int ?[PortCount];
                var duties = new byte?[PortCount];

                bool found = false;

                // Query all ports.
                for (int port = 0; port < PortCount; ++port)
                {
                    if (!TryReadPort(port, out var speed, out var duty))
                    {
                        continue;
                    }

                    speeds[port] = speed;
                    duties[port] = duty;

                    found = true;
                }

                if (!found)
                {
                    return false;
                }

                for (int port = 0; port < PortCount; ++port)
                {
                    var number = port + 1;

                    var fan = AddSensor(HardwareSensorID.FanPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanNumber, number),
                        SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                    AddSensor(HardwareSensorID.DutyPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, number),
                        SensorType.Level, HardwareUnits.Percent);

                    _controls[port] = AddFanControl(
                        HardwareControlID.ControlPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, number),
                        fan.ID, ControlType.Fan, true, false, Options.EnableFanControlWrites, 20,
                        HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));

                    ApplyPort(port, speeds[port], duties[port]);
                }

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (_syncRoot)
            {
                bool found = false;

                // Read all ports.
                for (int port = 0; port < PortCount; ++port)
                {
                    if (TryReadPort(port, out var speed, out var duty))
                    {
                        ApplyPort(port, speed, duty);
                        found = true;
                    }
                    else
                    {
                        ApplyPort(port, null, null);
                    }
                }

                return found;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            lock (_syncRoot)
            {
                var port = Array.IndexOf(_controls, control);

                if (port < 0 || control == null || !control.CanSetManualDuty
                 || !_originalDuties[port].HasValue)
                {
                    return false;
                }

                var duty = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);

                _changedPorts[port] = true;

                if (!TryWriteSpeed(port, duty))
                {
                    if (TryWriteSpeed(port, _originalDuties[port].Value))
                    {
                        _changedPorts[port] = false;
                    }

                    return false;
                }

                control.CurrentDutyPercent = duty;
                control.CurrentMode        = FanControlMode.ManualDuty;

                SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (port + 1), duty);

                return true;
            }
        }

        /// <summary>
        /// Accepts only the documented Riing Plus USB product range.
        /// </summary>
        /// <param name="device">The enumerated HID interface.</param>
        /// <returns>Whether the device is a Riing Plus controller.</returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null && device.VendorID == VendorID
                && device.ProductID >= FirstProductID && device.ProductID <= LastProductID
                && (!device.InterfaceNumber.HasValue || device.InterfaceNumber.Value == 0);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Checks the echoed request. Decodes fan speed and duty for the port.
        /// </summary>
        /// <param name="report">The HID input report.</param>
        /// <param name="port">The zero-based requested port.</param>
        /// <param name="speed">The measured fan speed.</param>
        /// <param name="duty">The reported speed percentage.</param>
        /// <returns>Whether the response belongs to this port and is plausible.</returns>
        internal static bool TryDecodeFanData(byte[] report, int port, out int speed, out byte duty)
        {
            speed = 0;
            duty  = 0;

            if (report == null || report.Length < 8 || port < 0 || port >= PortCount
             || report[0] != 0 || report[1] != ReadFanDataCommand || report[2] != FanCommandGroup
             || report[3] != port + 1 || report[5] > 100)
            {
                return false;
            }

            var measured = report[6] | report[7] << 8;

            if (measured > 20000)
            {
                return false;
            }

            speed = measured;
            duty  = report[5];

            return true;
        }

        /// <summary>
        /// Builds a channel-specific HID speed command.
        /// </summary>
        /// <param name="port">The zero-based physical port.</param>
        /// <param name="duty">The target duty percentage.</param>
        /// <returns>The HID command prefix.</returns>
        internal static byte[] CreateSpeedReport(int port, byte duty)
        {
            if (port < 0 || port >= PortCount || duty > 100)
            {
                throw new ArgumentOutOfRangeException(port < 0 || port >= PortCount ? nameof(port) : nameof(duty));
            }

            return new byte[] { 0, SetFanDutyCommand, FanCommandGroup, (byte)(port + 1), 0x01, duty };
        }

        #endregion

        #region Private

        /// <summary>
        /// Queries the state of one physical controller port.
        /// </summary>
        /// <param name="port">The zero-based physical port.</param>
        /// <param name="speed">The measured fan speed.</param>
        /// <param name="duty">The current speed percentage.</param>
        /// <returns>Whether a valid response was received.</returns>
        private bool TryReadPort(int port, out int speed, out byte duty)
        {
            speed = 0;
            duty  = 0;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                if (!TryWrite(stream, new byte[] { 0, ReadFanDataCommand, FanCommandGroup, (byte)(port + 1) }))
                {
                    return false;
                }

                // The controller may return a stale response, so retry a few times.
                for (int attempt = 0; attempt < 3; ++attempt)
                {
                    if (!TryReadInput(stream, 8, out var report))
                    {
                        return false;
                    }

                    if (TryDecodeFanData(report, port, out speed, out duty))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Writes a duty and confirms the controller's success response.
        /// </summary>
        /// <param name="port">The zero-based physical port.</param>
        /// <param name="duty">The target duty percentage.</param>
        /// <returns>Whether the write was acknowledged.</returns>
        private bool TryWriteSpeed(int port, byte duty)
        {
            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                if (!TryWrite(stream, CreateSpeedReport(port, duty)))
                {
                    return false;
                }

                // The controller may return a stale response, so retry a few times.
                for (int attempt = 0; attempt < 3; ++attempt)
                {
                    if (!TryReadInput(stream, 4, out var report))
                    {
                        return false;
                    }

                    if (report[0] == 0 && report[1] == SetFanDutyCommand && report[2] == FanCommandGroup)
                    {
                        return report[3] == 0xFC;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Updates one pair of sensor values from validated telemetry.
        /// </summary>
        /// <param name="port">The zero-based physical port.</param>
        /// <param name="speed">The measured speed, if available.</param>
        /// <param name="duty">The reported duty, if available.</param>
        private void ApplyPort(int port, int? speed, byte? duty)
        {
            var number = port + 1;

            SetSensorValue(HardwareSensorID.FanPrefix  + "Fan" + number, speed);
            SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + number, duty );

            _controls[port].CurrentDutyPercent = duty;
            _controls[port].CurrentMode        = duty.HasValue ? FanControlMode.ManualDuty : FanControlMode.Unknown;
        }

        #endregion

        #region Interface Implementations

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            lock (_syncRoot)
            {
                var port = Array.IndexOf(_controls, control);

                if (port < 0 || control == null || !control.CanWrite)
                {
                    return false;
                }

                if (_originalDuties[port].HasValue)
                {
                    return true;
                }

                if (!TryReadPort(port, out _, out var duty))
                {
                    return false;
                }

                _originalDuties[port] = duty;

                return true;
            }
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            lock (_syncRoot)
            {
                bool success = true;

                for (int port = 0; port < PortCount; ++port)
                {
                    if (!_changedPorts[port])
                    {
                        continue;
                    }

                    if (!_originalDuties[port].HasValue || !TryWriteSpeed(port, _originalDuties[port].Value))
                    {
                        success = false;
                        continue;
                    }

                    _changedPorts[port] = false;
                    _controls[port].CurrentDutyPercent = _originalDuties[port].Value;

                    SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (port + 1), _originalDuties[port].Value);
                }

                return success;
            }
        }

        #endregion
    }
}
