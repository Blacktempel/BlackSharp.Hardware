// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the enermax PSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class EnermaxPSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EnermaxPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public EnermaxPSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(
                deviceInfo,
                options,
                "Enermax",
                deviceInfo.GetProductNameOrDefault("Power Supply"),
                PSUProtocol.EnermaxHID)
        {
            AddSensor("InputVoltage", SensorNameKey.InputVoltage, SensorType.Voltage, HardwareUnits.Volts);

            AddRailSensors("12V1", "12V1");
            AddRailSensors("12V2", "12V2");
            AddRailSensors("5V"  , "5V"  );
            AddRailSensors("3V3" , "3.3V");

            AddSensor("Temperature", SensorNameKey.Temperature, SensorType.Temperature, HardwareUnits.Celsius);
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            TryWrite(new byte[] { 0, 0x82, 3, 0x40, 0x25, 5 });
            TryWrite(new byte[] { 0, 0x82, 3, 0x40, 0x24, 5 });
            TryWrite(new byte[] { 0, 0x82, 3, 0x40, 0x23, 5 });

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            ClearSensorValues();

            bool succeeded    = false;
            var  inputVoltage = ReadValue(0x27, ref succeeded);
            var  voltage12V1  = ReadValue(0x28, ref succeeded);
            var  voltage5     = ReadValue(0x29, ref succeeded);
            var  voltage3V3   = ReadValue(0x2A, ref succeeded);
            var  voltage12V2  = ReadValue(0x2B, ref succeeded);
            var  current12V1  = ReadValue(0x2C, ref succeeded);
            var  current5     = ReadValue(0x2D, ref succeeded);
            var  current3V3   = ReadValue(0x2E, ref succeeded);
            var  current12V2  = ReadValue(0x2F, ref succeeded);
            var  temperature  = ReadValue(0x30, ref succeeded);

            SetSensorValue("InputVoltage", inputVoltage);

            SetRailSensorValues("12V1", voltage12V1, current12V1);
            SetRailSensorValues("12V2", voltage12V2, current12V2);
            SetRailSensorValues("5V"  , voltage5   , current5   );
            SetRailSensorValues("3V3" , voltage3V3 , current3V3 );

            SetSensorValue("Temperature", temperature);

            return succeeded;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads value from the underlying device or platform.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="succeeded">The succeeded used by the operation.</param>
        /// <returns>The value value read from the underlying device or platform.</returns>
        private double? ReadValue(byte register, ref bool succeeded)
        {
            var request = new byte[] { 0, 0x83, 2, 0x40, register, 0 };

            if (!TryExchange(
                request,
                7,
                response => response.Length >= 7 && response[1] == 0x83 && response[3] == 0x40 && response[4] == register,
                5,
                0,
                out var response))
            {
                return null;
            }

            succeeded = true;

            return PSUValueDecoder.DecodeLinear11(ReadUInt16LittleEndian(response, 5));
        }

        #endregion
    }
}
