// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the GIGABYTE PSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class GigabytePSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabytePSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public GigabytePSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(
                deviceInfo,
                options,
                "Gigabyte",
                deviceInfo.GetProductNameOrDefault("Power Supply"),
                PSUProtocol.GigabyteHID)
        {
            AddSensor("12VCurrent" , SensorNameKey.Voltage12Current     , SensorType.Current    , HardwareUnits.Amperes             );
            AddSensor("5VCurrent"  , SensorNameKey.Voltage5Current      , SensorType.Current    , HardwareUnits.Amperes             );
            AddSensor("3V3Current" , SensorNameKey.Voltage3Point3Current, SensorType.Current    , HardwareUnits.Amperes             );
            AddSensor("OutputPower", SensorNameKey.OutputPower          , SensorType.Power      , HardwareUnits.Watts               );
            AddSensor("12VPower"   , SensorNameKey.Voltage12Power       , SensorType.Power      , HardwareUnits.Watts               );
            AddSensor("5VPower"    , SensorNameKey.Voltage5Power        , SensorType.Power      , HardwareUnits.Watts               );
            AddSensor("3V3Power"   , SensorNameKey.Voltage3Point3Power  , SensorType.Power      , HardwareUnits.Watts               );
            AddSensor("Temperature", SensorNameKey.Temperature          , SensorType.Temperature, HardwareUnits.Celsius             );
            AddSensor("Fan"        , SensorNameKey.Fan                  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        const int ReportLength = 0x1800;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Refresh()
        {
            // Clear the previous sample before issuing the vendor status command so failed exchanges
            // cannot leave stale values visible as current readings.
            ClearSensorValues();

            var request = new byte[ReportLength];

            request[0] = 0x99;
            request[1] = 0xAC;

            if (!TryExchange(
                request,
                20,
                response => response.Length >= 20 && response[0] == 0x99 && response[1] == 0xAC,
                5,
                0,
                out var response))
            {
                return false;
            }

            SetSensorValue("OutputPower", ReadUInt16BigEndian(response, 2)          );
            SetSensorValue("12VPower"   , ReadUInt16BigEndian(response, 4)          );
            SetSensorValue("5VPower"    , ReadUInt16BigEndian(response, 6)          );
            SetSensorValue("3V3Power"   , ReadUInt16BigEndian(response, 8)          );
            SetSensorValue("12VCurrent" , ReadUInt16BigEndian(response, 10) /   10.0);
            SetSensorValue("5VCurrent"  , ReadUInt16BigEndian(response, 12) / 1000.0);
            SetSensorValue("3V3Current" , ReadUInt16BigEndian(response, 14) / 1000.0);
            SetSensorValue("Temperature", ReadUInt16BigEndian(response, 16)         );

            var fan = ReadUInt16BigEndian(response, 18);

            SetSensorValue("Fan", fan > 5000 ? 0 : fan);

            return true;
        }

        #endregion
    }
}
