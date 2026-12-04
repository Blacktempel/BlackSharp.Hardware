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
    /// Provides the cooler master XPSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CoolerMasterXPSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CoolerMasterXPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public CoolerMasterXPSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(
                deviceInfo,
                options,
                "Cooler Master",
                deviceInfo.GetProductNameOrDefault("Power Supply"),
                PSUProtocol.CoolerMasterXHID)
        {
            AddSensor("InputVoltage", SensorNameKey.InputVoltage, SensorType.Voltage, HardwareUnits.Volts  );
            AddSensor("InputCurrent", SensorNameKey.InputCurrent, SensorType.Current, HardwareUnits.Amperes);
            AddSensor("InputPower"  , SensorNameKey.InputPower  , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("OutputPower" , SensorNameKey.OutputPower , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("Efficiency"  , SensorNameKey.Efficiency  , SensorType.Level  , HardwareUnits.Percent);

            AddRailSensors("12V", "12V" );
            AddRailSensors("5V" , "5V"  );
            AddRailSensors("3V3", "3.3V");

            AddSensor("HotspotTemperature", SensorNameKey.HotspotTemperature, SensorType.Temperature, HardwareUnits.Celsius             );
            AddSensor("AmbientTemperature", SensorNameKey.AmbientTemperature, SensorType.Temperature, HardwareUnits.Celsius             );
            AddSensor("Fan"               , SensorNameKey.Fan               , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known sensor packet entries used by this component.
        /// </summary>
        private byte[] _sensorPacket;

        /// <summary>
        /// Stores the known hotspot packet entries used by this component.
        /// </summary>
        private byte[] _hotspotPacket;

        /// <summary>
        /// Stores the known ambient packet entries used by this component.
        /// </summary>
        private byte[] _ambientPacket;

        /// <summary>
        /// Stores the known fan packet entries used by this component.
        /// </summary>
        private byte[] _fanPacket;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            return TryWrite(new byte[] { 0x02, 0x04 });
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            var received = ReadAvailableReports(2, 23, 2, CacheFrame);

            ApplyCachedValues();

            return received;
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies cached values.
        /// </summary>
        private void ApplyCachedValues()
        {
            // Publish one coherent sensor snapshot from the cached register block instead of exposing values while the block is still being refreshed.
            if (_sensorPacket != null && _sensorPacket.Length >= 23)
            {
                var inputPower  = ReadUInt16LittleEndian(_sensorPacket, 4);
                var outputPower = ReadUInt16LittleEndian(_sensorPacket, 6);

                SetSensorValue("InputVoltage", ReadUInt16LittleEndian(_sensorPacket, 1) * 0.1);
                SetSensorValue("InputCurrent", _sensorPacket[3] * 0.1                        );
                SetSensorValue("InputPower"  , inputPower                                    );
                SetSensorValue("OutputPower" , outputPower                                   );

                double? efficiencyPercent = null;

                if (PSUPowerEstimator.TryCalculateEfficiency(outputPower, inputPower, out var calculatedEfficiencyPercent))
                {
                    efficiencyPercent = calculatedEfficiencyPercent;
                }

                SetSensorValue("Efficiency", efficiencyPercent);

                SetRail("3V3", _sensorPacket, 8 );
                SetRail("5V" , _sensorPacket, 13);
                SetRail("12V", _sensorPacket, 18);
            }

            if (_hotspotPacket != null && _hotspotPacket.Length >= 2)
            {
                SetSensorValue("HotspotTemperature", unchecked((sbyte)_hotspotPacket[1]));
            }

            if (_ambientPacket != null && _ambientPacket.Length >= 2)
            {
                SetSensorValue("AmbientTemperature", unchecked((sbyte)_ambientPacket[1]));
            }

            if (_fanPacket != null && _fanPacket.Length >= 3)
            {
                SetSensorValue("Fan", ReadUInt16LittleEndian(_fanPacket, 1));
            }
        }

        /// <summary>
        /// Processes cache frame for the cooler master XPSU device component.
        /// </summary>
        /// <param name="frame">The frame used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool CacheFrame(byte[] frame, int length)
        {
            int  offset       = frame[0] == 0 && length > 1 && frame[1] >= 3 && frame[1] <= 6 ? 1 : 0;
            byte packetType   = frame[offset];
            int  packetLength = length - offset;

            // Some adapters prepend a zero byte; normalize that framing quirk before caching packet types 3 through 6.
            if (packetType < 3 || packetType > 6 || packetLength < 2)
            {
                return false;
            }

            var packet = new byte[packetLength];

            Buffer.BlockCopy(frame, offset, packet, 0, packetLength);

            switch (packetType)
            {
                case 3:
                {
                    if (packetLength < 23)
                    {
                        return false;
                    }

                    _sensorPacket = packet;
                } break;
                case 4:
                {
                    _hotspotPacket = packet;
                } break;
                case 5:
                {
                    _ambientPacket = packet;
                } break;
                case 6:
                {
                    if (packetLength < 3)
                    {
                        return false;
                    }

                    _fanPacket = packet;
                } break;
            }

            return true;
        }

        /// <summary>
        /// Updates rail.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        private void SetRail(string localID, byte[] data, int offset)
        {
            SetSensorValue(localID + "Voltage", data[offset] * 0.1                            );
            SetSensorValue(localID + "Current", ReadUInt16LittleEndian(data, offset + 1) * 0.1);
            SetSensorValue(localID + "Power"  , ReadUInt16LittleEndian(data, offset + 3)      );
        }

        #endregion
    }
}
