// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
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
    /// Provides the NZXT kraken V 2 device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class NZXTKrakenV2Device : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NZXTKrakenV2Device"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public NZXTKrakenV2Device(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "NZXT", "NZXT Kraken X", CoolerProtocol.NZXTKrakenV2)
        {
            Name = "NZXT Kraken X";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int  ReportLength = 64;

        /// <summary>
        /// Defines the fixed fan channel value used by this component.
        /// </summary>
        private const byte FanChannel   = 0x00;

        /// <summary>
        /// Defines the fixed pump channel value used by this component.
        /// </summary>
        private const byte PumpChannel  = 0x40;

        /// <summary>
        /// Stores the known get firmware info entries used by this component.
        /// </summary>
        private static readonly byte[] s_getFirmwareInfo = { 0x10, 0x01 };

        /// <summary>
        /// Stores the manual refresh interval state associated with this instance.
        /// </summary>
        private readonly TimeSpan       _manualRefreshInterval = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Stores the fan control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel _fanControl;

        /// <summary>
        /// Stores the last manual refresh utc state associated with this instance.
        /// </summary>
        private DateTime                _lastManualRefreshUtc  = DateTime.MinValue;

        /// <summary>
        /// Stores the pump control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel _pumpControl;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadFirmwareVersion(s_getFirmwareInfo, ReportLength, 0x11, 0x01, 0x11, 0x12, 0x13, 10))
            {
                return false;
            }

            InitializeSensorModel();

            Refresh();

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!TryReadInput(ReportLength, out var data))
            {
                ClearSensorValues();

                return false;
            }

            if (data[0] != 0x04 || data[1] == 0)
            {
                return false;
            }

            UpdateTelemetry(data);

            if (DateTime.UtcNow - _lastManualRefreshUtc >= _manualRefreshInterval)
            {
                RefreshManualControl(_fanControl , FanChannel );
                RefreshManualControl(_pumpControl, PumpChannel);
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetAutomaticFanControl(CoolerFanControlChannel control)
        {
            if (!IsFanControl(control) || !control.CanSetAutomaticMode)
            {
                return false;
            }

            control.CurrentMode        = FanControlMode.Automatic;
            control.CurrentDutyPercent = null;

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            if (!IsFanControl(control) || !control.CanSetManualDuty)
            {
                return false;
            }

            var  duty    = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);
            byte channel = ReferenceEquals(control, _pumpControl) ? PumpChannel : FanChannel;

            if (!WriteDuty(channel, duty))
            {
                return false;
            }

            control.CurrentMode        = FanControlMode.ManualDuty;
            control.CurrentDutyPercent = duty;

            _lastManualRefreshUtc = DateTime.UtcNow;

            return true;
        }

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null
                && device.VendorID  == 0x1E71
                && device.ProductID == 0x170E;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates the fixed Kraken V2 sensor and control topology.
        /// </summary>
        internal void InitializeSensorModel()
        {
            AddSensor(HardwareSensorID.TemperaturePrefix + "Liquid", SensorNameKey.Liquid, SensorType.Temperature, HardwareUnits.Celsius);

            var pumpSensor = AddSensor(HardwareSensorID.FanPrefix + "Pump", SensorNameKey.Pump, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);
            var fanSensor  = AddSensor(HardwareSensorID.FanPrefix + "Fans", SensorNameKey.Fans, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

            _pumpControl =
                AddFanControl(HardwareControlID.ControlPrefix + "Pump",
                SensorNameKey.PumpControl,
                pumpSensor.ID,
                ControlType.Pump,
                true,
                true,
                Options.EnableFanControlWrites,
                60,
                "NZXT Kraken V2 pump writes use fixed duty values; values below 60 percent are clamped for pump safety.");

            _fanControl =
                AddFanControl(HardwareControlID.ControlPrefix + "Fans",
                SensorNameKey.FansControl,
                fanSensor.ID,
                ControlType.Fan,
                true,
                true,
                Options.EnableFanControlWrites,
                0,
                "NZXT Kraken V2 fan writes use fixed duty values and must be refreshed while manual control is active.");
        }

        /// <summary>
        /// Applies a validated Kraken V2 status report to its sensors.
        /// </summary>
        /// <param name="data">The raw status report.</param>
        internal void UpdateTelemetry(byte[] data)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Liquid", data[1] + data[2] / 10.0 );
            SetSensorValue(HardwareSensorID.FanPrefix         + "Fans"  , data.ToUInt16BigEndian(3));
            SetSensorValue(HardwareSensorID.FanPrefix         + "Pump"  , data.ToUInt16BigEndian(5));
        }

        #endregion

        #region Private

        /// <summary>
        /// Refreshes manual control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        private void RefreshManualControl(CoolerFanControlChannel control, byte channel)
        {
            if (control == null
             || control.CurrentMode != FanControlMode.ManualDuty
             || !control.CurrentDutyPercent.HasValue)
            {
                return;
            }

            if (WriteDuty(channel, (byte)ClampDuty((int)Math.Round(control.CurrentDutyPercent.Value), control.MinimumDutyPercent)))
            {
                _lastManualRefreshUtc = DateTime.UtcNow;
            }
        }

        /// <summary>
        /// Writes duty to the underlying device or platform.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteDuty(byte channel, byte duty)
        {
            return TryWrite(new byte[] { 0x02, 0x4D, channel, 0x00, duty });
        }

        #endregion
    }
}
