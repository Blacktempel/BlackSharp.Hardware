// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Gigabyte
{
    /// <summary>
    /// Reads telemetry from AORUS WATERFORCE X240, X280, and X360 coolers. Controls the fans and pump over HID.
    /// </summary>
    internal sealed class GigabyteWaterforceXDevice : HIDCoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes the HID transport for one supported cooler.
        /// </summary>
        /// <param name="device">The enumerated cooler interface.</param>
        /// <param name="options">The cooler provider options.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        internal GigabyteWaterforceXDevice(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "GIGABYTE", "AORUS WATERFORCE X", CoolerProtocol.GigabyteWaterforceX, connection)
        {
            Name = "AORUS WATERFORCE X";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the USB vendor.
        /// </summary>
        private const int VendorID = 0x1044;

        /// <summary>
        /// Identifies the WATERFORCE X controller family.
        /// </summary>
        private const int ProductID = 0x7A4D;

        /// <summary>
        /// Identifies WATERFORCE X HID reports.
        /// </summary>
        private const byte ReportID = 0x99;

        /// <summary>
        /// Identifies status requests and responses.
        /// </summary>
        private const byte StatusCommand = 0xDA;

        /// <summary>
        /// Identifies pump-mode setting reports.
        /// </summary>
        private const byte PumpModeCommand = 0xE5;

        /// <summary>
        /// Defines the smallest complete status report.
        /// </summary>
        private const int MinimumStatusLength = 15;

        /// <summary>
        /// Defines the lowest valid manual fan target.
        /// </summary>
        private const int MinimumFanRPM = 750;

        /// <summary>
        /// Defines the last manual target below the device's automatic-mode threshold.
        /// </summary>
        private const int MaximumManualFanRPM = 2799;

        /// <summary>
        /// Serializes status requests with the periodically renewed fan and pump overrides.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the fan control channel after model initialization.
        /// </summary>
        private CoolerFanControlChannel _fanControl;

        /// <summary>
        /// Stores the pump control channel after model initialization.
        /// </summary>
        private CoolerFanControlChannel _pumpControl;

        /// <summary>
        /// Holds the optional manual fan target; absent means device automatic mode.
        /// </summary>
        private int? _manualFanRPM;

        /// <summary>
        /// Holds the optional forced pump mode; absent means device automatic mode.
        /// </summary>
        private bool? _manualPumpTurbo;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadStatus(out var status))
            {
                return false;
            }

            var fan  = AddSensor(HardwareSensorID.FanPrefix + "Fan" , new LocalizedSensorName(SensorNameKey.FanNumber , 1), SensorType.Fan, HardwareUnits.RevolutionsPerMinute);
            var pump = AddSensor(HardwareSensorID.FanPrefix + "Pump", new LocalizedSensorName(SensorNameKey.PumpNumber, 1), SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

            AddSensor(HardwareSensorID.TemperaturePrefix + "Coolant", SensorNameKey.CoolantTemperature, SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor(HardwareSensorID.DutyPrefix        + "Fan"    , SensorNameKey.FanControl        , SensorType.Level      , HardwareUnits.Percent);
            AddSensor(HardwareSensorID.DutyPrefix        + "Pump"   , SensorNameKey.PumpControl       , SensorType.Level      , HardwareUnits.Percent);

            var enableWrites = Options.EnableFanControlWrites && OutputReportLength >= 16;

            _fanControl = AddFanControl(
                HardwareControlID.ControlPrefix + "Fan",
                new LocalizedSensorName(SensorNameKey.FanControl),
                fan.ID,
                ControlType.Fan,
                true,
                true,
                enableWrites,
                0,
                HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));

            _pumpControl = AddFanControl(
                HardwareControlID.ControlPrefix + "Pump",
                new LocalizedSensorName(SensorNameKey.PumpControl),
                pump.ID,
                ControlType.Pump,
                true,
                true,
                enableWrites,
                0,
                HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));

            ApplyStatus(status);
            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (_syncRoot)
            {
                if (!TryReadStatus(out var status))
                {
                    ClearSensorValues();
                    return false;
                }

                ApplyStatus(status);

                // Renew the manual fan and pump targets to keep the overrides active.
                if (_manualFanRPM.HasValue)
                {
                    _ = TryWrite(CreateFanTargetReport(_manualFanRPM.Value));
                }

                if (_manualPumpTurbo.HasValue)
                {
                    _ = TryWritePumpMode(_manualPumpTurbo.Value);
                }

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            if (control == null || !control.CanSetManualDuty)
            {
                return false;
            }

            lock (_syncRoot)
            {
                var duty = ClampDuty(dutyPercent, control.MinimumDutyPercent);

                if (ReferenceEquals(control, _fanControl))
                {
                    var target = Math.Max(MinimumFanRPM, Math.Min(MaximumManualFanRPM, (int)Math.Round(duty / 100D * 2800)));

                    if (!TryWrite(CreateFanTargetReport(target)))
                    {
                        return false;
                    }

                    _manualFanRPM = target;
                }
                else if (ReferenceEquals(control, _pumpControl))
                {
                    var turbo = duty >= 50;

                    if (!TryWritePumpMode(turbo))
                    {
                        return false;
                    }

                    _manualPumpTurbo = turbo;
                }
                else
                {
                    return false;
                }

                control.CurrentDutyPercent = duty;
                control.CurrentMode        = FanControlMode.ManualDuty;

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetAutomaticFanControl(CoolerFanControlChannel control)
        {
            if (control == null || !control.CanSetAutomaticMode)
            {
                return false;
            }

            lock (_syncRoot)
            {
                if (ReferenceEquals(control, _fanControl))
                {
                    _manualFanRPM = null;
                }
                else if (ReferenceEquals(control, _pumpControl))
                {
                    _manualPumpTurbo = null;
                }
                else
                {
                    return false;
                }

                control.CurrentMode = FanControlMode.Automatic;

                return true;
            }
        }

        /// <summary>
        /// Accepts only the tested USB identity and its primary HID interface.
        /// </summary>
        /// <param name="device">The enumerated HID interface.</param>
        /// <returns>Whether the interface belongs to the supported cooler family.</returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null
                && device.VendorID == VendorID
                && device.ProductID == ProductID
                && (!device.InterfaceNumber.HasValue || device.InterfaceNumber.Value == 0);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Validates the status header and duty percentages. Decodes speed and temperature readings.
        /// </summary>
        /// <param name="report">The HID input report.</param>
        /// <param name="status">The validated status.</param>
        /// <returns>Whether the response is a complete WATERFORCE status report.</returns>
        internal static bool TryDecodeStatus(byte[] report, out GigabyteWaterforceXStatus status)
        {
            status = null;

            if (report == null || report.Length < MinimumStatusLength
             || report[0] != ReportID || report[1] != StatusCommand
             || report[8] > 100 || report[9] > 100 || report[14] > 9)
            {
                return false;
            }

            var fanRPM  = report[2] | report[3] << 8;
            var pumpRPM = report[5] | report[6] << 8;

            status = new GigabyteWaterforceXStatus(
                fanRPM,
                pumpRPM,
                report[8],
                report[9],
                report[13] + report[14] / 10D);

            return true;
        }

        /// <summary>
        /// Creates a flat manual fan curve below the device's automatic-mode threshold.
        /// </summary>
        /// <param name="rpm">The manual fan target in RPM.</param>
        /// <returns>The fixed-width command prefix; HID framing pads it to the output-report length.</returns>
        internal static byte[] CreateFanTargetReport(int rpm)
        {
            if (rpm < MinimumFanRPM || rpm > MaximumManualFanRPM)
            {
                throw new ArgumentOutOfRangeException(nameof(rpm));
            }

            var report = new byte[16];

            report[0]  = ReportID;
            report[1]  = 0xE6;
            report[2]  = 0x01;
            report[3]  = 0x01;
            report[7]  = 0x1E;
            report[10] = 0x32;
            report[13] = 0x41;

            for (int index = 5; index <= 14; index += 3)
            {
                report[index]     = (byte)(rpm >> 8);
                report[index + 1] = (byte)rpm;
            }

            return report;
        }

        #endregion

        #region Private

        /// <summary>
        /// Updates the registered sensors and current control state.
        /// </summary>
        /// <param name="status">The validated device response.</param>
        private void ApplyStatus(GigabyteWaterforceXStatus status)
        {
            SetSensorValue(HardwareSensorID.FanPrefix         + "Fan"    , status.FanRPM         );
            SetSensorValue(HardwareSensorID.FanPrefix         + "Pump"   , status.PumpRPM        );
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Coolant", status.CoolantCelsius );
            SetSensorValue(HardwareSensorID.DutyPrefix        + "Fan"    , status.FanDutyPercent );
            SetSensorValue(HardwareSensorID.DutyPrefix        + "Pump"   , status.PumpDutyPercent);

            _fanControl.CurrentDutyPercent = status.FanDutyPercent;
            _fanControl.CurrentMode        = _manualFanRPM.HasValue ? FanControlMode.ManualDuty : FanControlMode.Automatic;

            _pumpControl.CurrentDutyPercent = status.PumpDutyPercent;
            _pumpControl.CurrentMode        = _manualPumpTurbo.HasValue ? FanControlMode.ManualDuty : FanControlMode.Automatic;
        }

        /// <summary>
        /// Sends a status request and waits for the corresponding interrupt input report.
        /// </summary>
        /// <param name="status">The decoded status.</param>
        /// <returns>Whether the device supplied a valid response.</returns>
        private bool TryReadStatus(out GigabyteWaterforceXStatus status)
        {
            status = null;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                // Try requesting a status report if the HID stream supports output reports.
                if (OutputReportLength >= 2)
                {
                    _ = TryWrite(stream, new byte[] { ReportID, StatusCommand });
                }

                for (int attempt = 0; attempt < 3; ++attempt)
                {
                    if (TryReadInput(stream, MinimumStatusLength, out var response)
                     && TryDecodeStatus(response, out status))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Applies the device's three-report balanced or turbo pump command atomically.
        /// </summary>
        /// <param name="turbo">Whether the pump should use turbo mode.</param>
        /// <returns>Whether all three reports were sent.</returns>
        private bool TryWritePumpMode(bool turbo)
        {
            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                return TryWrite(stream, new byte[] { ReportID, PumpModeCommand, 0x01, turbo ? (byte)0x06 : (byte)0x05 })
                    && TryWrite(stream, new byte[] { ReportID, PumpModeCommand, 0x02, turbo ? (byte)0x04 : (byte)0x00 })
                    && TryWrite(stream, new byte[] { ReportID, 0xB6 });
            }
        }

        #endregion

        #region Interface Implementations

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            return IsFanControl(control) && control.CanWrite;
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            lock (_syncRoot)
            {
                // The controller falls back to its firmware curve once manual commands stop arriving.
                _manualFanRPM    = null;
                _manualPumpTurbo = null;

                if (_fanControl != null)
                {
                    _fanControl.CurrentMode = FanControlMode.Automatic;
                }

                if (_pumpControl != null)
                {
                    _pumpControl.CurrentMode = FanControlMode.Automatic;
                }

                return true;
            }
        }

        #endregion
    }
}
