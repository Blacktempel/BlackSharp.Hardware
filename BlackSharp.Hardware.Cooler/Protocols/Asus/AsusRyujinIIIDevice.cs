// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Asus
{
    /// <summary>
    /// Reads telemetry from supported ASUS Ryujin III coolers. Controls the pump and embedded fan.
    /// </summary>
    internal sealed class AsusRyujinIIIDevice : HIDCoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes one known Ryujin III HID device.
        /// </summary>
        /// <param name="device">The enumerated HID interface.</param>
        /// <param name="options">The provider settings.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        internal AsusRyujinIIIDevice(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "ASUS", GetModel(device.ProductID), CoolerProtocol.AsusRyujinIII, connection)
        {
            Name = GetModel(device.ProductID);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies ASUS HID devices.
        /// </summary>
        private const int VendorID = 0x0B05;

        /// <summary>
        /// Identifies the Ryujin III Extreme model.
        /// </summary>
        private const int ExtremeProductID = 0x1BCB;

        /// <summary>
        /// Identifies the Ryujin III 360 model.
        /// </summary>
        private const int Ryujin360ProductID = 0x1AA2;

        /// <summary>
        /// Identifies the Ryujin III EVA model.
        /// </summary>
        private const int EVAProductID = 0x1ADE;

        /// <summary>
        /// Identifies the white Ryujin III model.
        /// </summary>
        private const int WhiteProductID = 0x1ADA;

        /// <summary>
        /// Identifies the Ryujin III HID report family.
        /// </summary>
        private const byte ReportID = 0xEC;

        /// <summary>
        /// Identifies duty replies and duty-setting commands.
        /// </summary>
        private const byte DutyCommand = 0x1A;

        /// <summary>
        /// Identifies status replies.
        /// </summary>
        private const byte StatusCommand = 0x19;

        /// <summary>
        /// Requests the current pump and fan duties.
        /// </summary>
        private const byte DutyQueryCommand = 0x9A;

        /// <summary>
        /// Requests the current temperature and tachometers.
        /// </summary>
        private const byte StatusQueryCommand = 0x99;

        /// <summary>
        /// Selects manual duty mode in a duty-setting command.
        /// </summary>
        private const byte ManualDutyMode = 0x01;

        /// <summary>
        /// Defines the expected input/output report length.
        /// </summary>
        private const int ReportLength = 65;

        /// <summary>
        /// Serializes HID commands and reversible duty changes.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the pump channel after sensor initialization.
        /// </summary>
        private CoolerFanControlChannel _pumpControl;

        /// <summary>
        /// Stores the embedded fan channel after sensor initialization.
        /// </summary>
        private CoolerFanControlChannel _fanControl;

        /// <summary>
        /// Saves the pump duty before this instance changes it.
        /// </summary>
        private int? _originalPumpDuty;

        /// <summary>
        /// Saves the embedded fan duty before this instance changes it.
        /// </summary>
        private int? _originalFanDuty;

        /// <summary>
        /// Indicates that the pump was modified and still needs restoration.
        /// </summary>
        private bool _changedPump;

        /// <summary>
        /// Indicates that the embedded fan was modified and still needs restoration.
        /// </summary>
        private bool _changedFan;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (_syncRoot)
            {
                if (InputReportLength < ReportLength || OutputReportLength < ReportLength
                 || !TryReadSnapshot(out var temperature, out var pumpRPM, out var fanRPM, out var pumpDuty, out var fanDuty))
                {
                    return false;
                }

                var pumpSensor = AddSensor(HardwareSensorID.FanPrefix + "Pump"   , new LocalizedSensorName(SensorNameKey.PumpNumber, 1), SensorType.Fan, HardwareUnits.RevolutionsPerMinute);
                var fanSensor  = AddSensor(HardwareSensorID.FanPrefix + "PumpFan", new LocalizedSensorName(SensorNameKey.FanNumber , 1), SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                AddSensor(HardwareSensorID.TemperaturePrefix + "Coolant", SensorNameKey.CoolantTemperature, SensorType.Temperature, HardwareUnits.Celsius);
                AddSensor(HardwareSensorID.DutyPrefix        + "Pump"   , SensorNameKey.PumpControl       , SensorType.Level      , HardwareUnits.Percent);
                AddSensor(HardwareSensorID.DutyPrefix        + "PumpFan", SensorNameKey.FanControl        , SensorType.Level      , HardwareUnits.Percent);

                _pumpControl = AddFanControl(
                    HardwareControlID.ControlPrefix + "Pump",
                    new LocalizedSensorName(SensorNameKey.PumpControl),
                    pumpSensor.ID,
                    ControlType.Pump,
                    true,
                    false,
                    Options.EnableFanControlWrites,
                    0,
                    HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));

                _fanControl = AddFanControl(
                    HardwareControlID.ControlPrefix + "PumpFan",
                    new LocalizedSensorName(SensorNameKey.FanControl),
                    fanSensor.ID,
                    ControlType.Fan,
                    true,
                    false,
                    Options.EnableFanControlWrites,
                    0,
                    HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));

                ApplySnapshot(temperature, pumpRPM, fanRPM, pumpDuty, fanDuty);
                return true;
            }
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (_syncRoot)
            {
                if (!TryReadSnapshot(out var temperature, out var pumpRPM, out var fanRPM, out var pumpDuty, out var fanDuty))
                {
                    ClearSensorValues();
                    return false;
                }

                ApplySnapshot(temperature, pumpRPM, fanRPM, pumpDuty, fanDuty);
                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            lock (_syncRoot)
            {
                if (control == null || !control.CanSetManualDuty
                 || !ReferenceEquals(control, _pumpControl) && !ReferenceEquals(control, _fanControl)
                 || !_originalPumpDuty.HasValue || !_originalFanDuty.HasValue
                 || !TryReadDuty(out var currentPump, out var currentFan))
                {
                    return false;
                }

                var duty = ClampDuty(dutyPercent, control.MinimumDutyPercent);

                var pumpDuty = ReferenceEquals(control, _pumpControl) ? duty : currentPump;
                var fanDuty  = ReferenceEquals(control, _fanControl ) ? duty : currentFan;

                if (!TryWrite(new byte[] { ReportID, DutyCommand, ManualDutyMode, (byte)pumpDuty, (byte)fanDuty })
                 || !TryReadDuty(out var verifiedPump, out var verifiedFan)
                 || verifiedPump != pumpDuty || verifiedFan != fanDuty)
                {
                    return false;
                }

                _changedPump |= ReferenceEquals(control, _pumpControl);
                _changedFan  |= ReferenceEquals(control, _fanControl );

                control.CurrentDutyPercent = duty;
                control.CurrentMode        = FanControlMode.ManualDuty;

                return true;
            }
        }

        /// <summary>
        /// Accepts only Ryujin III products whose pump protocol is documented.
        /// </summary>
        /// <param name="device">The enumerated HID device.</param>
        /// <returns>Whether the device uses this protocol.</returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null && device.VendorID == VendorID
                && (   device.ProductID == ExtremeProductID
                    || device.ProductID == Ryujin360ProductID
                    || device.ProductID == EVAProductID
                    || device.ProductID == WhiteProductID);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Checks and decodes a Ryujin III status report.
        /// </summary>
        /// <param name="report">The HID input report.</param>
        /// <param name="temperature">The liquid temperature in Celsius.</param>
        /// <param name="pumpRPM">The measured pump speed.</param>
        /// <param name="fanRPM">The measured embedded fan speed.</param>
        /// <returns>Whether the report is valid.</returns>
        internal static bool TryDecodeStatus(byte[] report, out double temperature, out int pumpRPM, out int fanRPM)
        {
            temperature = 0;
            pumpRPM     = 0;
            fanRPM      = 0;

            if (report == null || report.Length < 12 || report[0] != ReportID || report[1] != StatusCommand || report[6] > 9)
            {
                return false;
            }

            temperature = report[ 5] + report[ 6] / 10D;
            pumpRPM     = report[ 7] | report[ 8] << 8;
            fanRPM      = report[10] | report[11] << 8;

            return temperature <= 120 && pumpRPM <= 10000 && fanRPM <= 10000;
        }

        /// <summary>
        /// Decodes the pump and embedded fan duty response.
        /// </summary>
        /// <param name="report">The HID input report.</param>
        /// <param name="pumpDuty">The current pump duty.</param>
        /// <param name="fanDuty">The current embedded fan duty.</param>
        /// <returns>Whether the report is valid.</returns>
        internal static bool TryDecodeDuty(byte[] report, out int pumpDuty, out int fanDuty)
        {
            pumpDuty = 0;
            fanDuty  = 0;

            if (report == null || report.Length < 6 || report[0] != ReportID || report[1] != DutyCommand
             || report[4] > 100 || report[5] > 100)
            {
                return false;
            }

            pumpDuty = report[4];
            fanDuty  = report[5];

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves the precise product name from its known USB product ID.
        /// </summary>
        /// <param name="productID">The USB product ID.</param>
        /// <returns>The model name.</returns>
        private static string GetModel(int productID)
        {
            return productID switch
            {
                ExtremeProductID   => "ASUS Ryujin III Extreme",
                Ryujin360ProductID => "ASUS Ryujin III 360",
                EVAProductID       => "ASUS Ryujin III EVA",
                WhiteProductID     => "ASUS Ryujin III White",
                _      => "ASUS Ryujin III",
            };
        }

        /// <summary>
        /// Requests a response matching the expected command header.
        /// </summary>
        /// <param name="stream">The opened HID stream.</param>
        /// <param name="command">The request command.</param>
        /// <param name="reply">The expected response command.</param>
        /// <param name="minimumLength">The shortest valid report.</param>
        /// <param name="report">The matching response.</param>
        /// <returns>Whether a matching report was read.</returns>
        private bool TryRequest(Stream stream, byte command, byte reply, int minimumLength, out byte[] report)
        {
            report = null;

            if (!TryWrite(stream, new byte[] { ReportID, command }))
            {
                return false;
            }

            // Retry up to three times to read a valid response.
            for (int attempt = 0; attempt < 3; ++attempt)
            {
                if (TryReadInput(stream, minimumLength, out var candidate)
                 && candidate[0] == ReportID && candidate[1] == reply)
                {
                    report = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Reads a consistent status and duty snapshot before publishing sensors.
        /// </summary>
        /// <param name="temperature">The liquid temperature.</param>
        /// <param name="pumpRPM">The pump speed.</param>
        /// <param name="fanRPM">The embedded fan speed.</param>
        /// <param name="pumpDuty">The pump duty.</param>
        /// <param name="fanDuty">The embedded fan duty.</param>
        /// <returns>Whether both requests succeeded.</returns>
        private bool TryReadSnapshot(out double temperature, out int pumpRPM, out int fanRPM, out int pumpDuty, out int fanDuty)
        {
            temperature = 0;
            pumpRPM = 0;
            fanRPM = 0;
            pumpDuty = 0;
            fanDuty = 0;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                return TryRequest(stream, DutyQueryCommand, DutyCommand, 6, out var dutyReport)
                    && TryDecodeDuty(dutyReport, out pumpDuty, out fanDuty)
                    && TryRequest(stream, StatusQueryCommand, StatusCommand, 12, out var statusReport)
                    && TryDecodeStatus(statusReport, out temperature, out pumpRPM, out fanRPM);
            }
        }

        /// <summary>
        /// Reads current duties immediately before a merged channel write.
        /// </summary>
        /// <param name="pumpDuty">The current pump duty.</param>
        /// <param name="fanDuty">The current embedded fan duty.</param>
        /// <returns>Whether a valid duty response was read.</returns>
        private bool TryReadDuty(out int pumpDuty, out int fanDuty)
        {
            pumpDuty = 0;
            fanDuty = 0;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                return TryRequest(stream, DutyQueryCommand, DutyCommand, 6, out var report)
                    && TryDecodeDuty(report, out pumpDuty, out fanDuty);
            }
        }

        /// <summary>
        /// Publishes the validated snapshot and current control duties.
        /// </summary>
        /// <param name="temperature">The liquid temperature.</param>
        /// <param name="pumpRPM">The pump speed.</param>
        /// <param name="fanRPM">The embedded fan speed.</param>
        /// <param name="pumpDuty">The pump duty.</param>
        /// <param name="fanDuty">The embedded fan duty.</param>
        private void ApplySnapshot(double temperature, int pumpRPM, int fanRPM, int pumpDuty, int fanDuty)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Coolant", temperature);
            SetSensorValue(HardwareSensorID.FanPrefix         + "Pump"   , pumpRPM    );
            SetSensorValue(HardwareSensorID.FanPrefix         + "PumpFan", fanRPM     );
            SetSensorValue(HardwareSensorID.DutyPrefix        + "Pump"   , pumpDuty   );
            SetSensorValue(HardwareSensorID.DutyPrefix        + "PumpFan", fanDuty    );

            _pumpControl.CurrentDutyPercent = pumpDuty;
            _fanControl .CurrentDutyPercent = fanDuty;
        }

        #endregion

        #region Interface Implementations

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            lock (_syncRoot)
            {
                if (control == null || !control.CanWrite
                 || !ReferenceEquals(control, _pumpControl) && !ReferenceEquals(control, _fanControl))
                {
                    return false;
                }

                if (_originalPumpDuty.HasValue && _originalFanDuty.HasValue)
                {
                    return true;
                }

                if (!TryReadDuty(out var pumpDuty, out var fanDuty))
                {
                    return false;
                }

                _originalPumpDuty = pumpDuty;
                _originalFanDuty  = fanDuty;

                return true;
            }
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            lock (_syncRoot)
            {
                if (!_changedPump && !_changedFan)
                {
                    return true;
                }

                if (!_originalPumpDuty.HasValue || !_originalFanDuty.HasValue
                 || !TryReadDuty(out var currentPump, out var currentFan))
                {
                    return false;
                }

                var pumpDuty = _changedPump ? _originalPumpDuty.Value : currentPump;
                var fanDuty  = _changedFan  ? _originalFanDuty .Value : currentFan;

                if (!TryWrite(new byte[] { ReportID, DutyCommand, ManualDutyMode, (byte)pumpDuty, (byte)fanDuty })
                 || !TryReadDuty(out var verifiedPump, out var verifiedFan)
                 || verifiedPump != pumpDuty || verifiedFan != fanDuty)
                {
                    return false;
                }

                _changedPump = false;
                _changedFan  = false;

                return true;
            }
        }

        #endregion
    }
}
