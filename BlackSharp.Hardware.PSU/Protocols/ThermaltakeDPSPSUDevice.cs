// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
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
    /// Provides the thermaltake DPSPSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class ThermaltakeDPSPSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ThermaltakeDPSPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public ThermaltakeDPSPSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(
                deviceInfo,
                options,
                "Thermaltake",
                deviceInfo.GetProductNameOrDefault("Power Supply"),
                PSUProtocol.ThermaltakeDPSHID)
        {
            AddSensor("InputVoltage", SensorNameKey.InputVoltage, SensorType.Voltage, HardwareUnits.Volts);

            AddRailSensors("12V", "12V" );
            AddRailSensors("5V" , "5V"  );
            AddRailSensors("3V3", "3.3V");

            AddSensor("Temperature", SensorNameKey.Temperature, SensorType.Temperature, HardwareUnits.Celsius             );
            AddSensor("Fan"        , SensorNameKey.Fan        , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute);
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            Exchange(0xFE, 0x31, out _);
            Exchange(0x31, 0x41, out _);
            Exchange(0x31, 0x33, out _);

            if (Exchange(0x31, 0x3D, out var payload))
            {
                var model = payload.ReadNullTerminatedASCIIString(0, payload.Length);

                if (!string.IsNullOrWhiteSpace(model))
                {
                    Model = model;
                    Name  = model;
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            ClearSensorValues();

            bool succeeded = false;

            succeeded |= ReadAndSet(0x33, "InputVoltage");

            var voltage12  = ReadValue(0x34, ref succeeded);
            var voltage5   = ReadValue(0x35, ref succeeded);
            var voltage3V3 = ReadValue(0x36, ref succeeded);
            var current12  = ReadValue(0x37, ref succeeded);
            var current5   = ReadValue(0x38, ref succeeded);
            var current3V3 = ReadValue(0x39, ref succeeded);

            SetRailSensorValues("12V", voltage12 , current12 );
            SetRailSensorValues("5V" , voltage5  , current5  );
            SetRailSensorValues("3V3", voltage3V3, current3V3);

            succeeded |= ReadAndSet(0x3A, "Temperature");
            succeeded |= ReadAndSet(0x3B, "Fan"        );

            return succeeded;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads and set from the underlying device or platform.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadAndSet(byte command, string localID)
        {
            bool succeeded = false;
            var  value     = ReadValue(command, ref succeeded);

            SetSensorValue(localID, value);

            return succeeded;
        }

        /// <summary>
        /// Reads value from the underlying device or platform.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="succeeded">The succeeded used by the operation.</param>
        /// <returns>The value value read from the underlying device or platform.</returns>
        private double? ReadValue(byte command, ref bool succeeded)
        {
            if (!Exchange(0x31, command, out var payload) || payload.Length < 2)
            {
                return null;
            }

            succeeded = true;

            return PSUValueDecoder.DecodeLinear11(ReadUInt16LittleEndian(payload, 0));
        }

        /// <summary>
        /// Processes exchange for the thermaltake DPSPSU device component.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="subcommand">The subcommand used by the operation.</param>
        /// <param name="payload">When this method returns, contains the payload result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool Exchange(byte command, byte subcommand, out byte[] payload)
        {
            return TryExchangeCommandPair(command, subcommand, 25, out payload);
        }

        #endregion
    }
}
