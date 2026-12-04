// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the high speed serial PSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class HighSpeedSerialPSUDevice : SerialPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HighSpeedSerialPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public HighSpeedSerialPSUDevice(SerialDeviceInfo deviceInfo, PSUHardwareProviderOptions options)
            : base(deviceInfo, options, deviceInfo.Manufacturer, deviceInfo.FriendlyName, PSUProtocol.HighSpeedSerial)
        {
            // The serial protocol exposes thirteen fixed rail channels. Assign conventional names to
            // the primary rails and stable indexed names to the remaining 12 V outputs.
            for (int channel = 1; channel <= 13; ++channel)
            {
                LocalizedSensorName voltageName;
                LocalizedSensorName currentName;
                LocalizedSensorName powerName;

                if (channel == 1)
                {
                    voltageName = new LocalizedSensorName(SensorNameKey.RailVoltage, "3.3V");
                    currentName = new LocalizedSensorName(SensorNameKey.RailCurrent, "3.3V");
                    powerName   = new LocalizedSensorName(SensorNameKey.RailPower  , "3.3V");
                }
                else
                {
                    voltageName = new LocalizedSensorName(SensorNameKey.ChannelVoltageNumber, channel);
                    currentName = new LocalizedSensorName(SensorNameKey.ChannelCurrentNumber, channel);
                    powerName   = new LocalizedSensorName(SensorNameKey.ChannelPowerNumber  , channel);
                }

                AddSensor("Channel" + channel + "Voltage", voltageName, SensorType.Voltage, HardwareUnits.Volts  );
                AddSensor("Channel" + channel + "Current", currentName, SensorType.Current, HardwareUnits.Amperes);
                AddSensor("Channel" + channel + "Power"  , powerName  , SensorType.Power  , HardwareUnits.Watts  );
            }

            AddSensor("ATXPower"          , SensorNameKey.AtxPowerTotal          , SensorType.Power, HardwareUnits.Watts);
            AddSensor("EPSPower"          , SensorNameKey.EpsPowerTotal          , SensorType.Power, HardwareUnits.Watts);
            AddSensor("PCIeSlotPower"     , SensorNameKey.PcieSlotPowerTotal     , SensorType.Power, HardwareUnits.Watts);
            AddSensor("PCIeConnectorPower", SensorNameKey.PcieConnectorPowerTotal, SensorType.Power, HardwareUnits.Watts);
            AddSensor("GPUPower"          , SensorNameKey.GpuPowerTotal          , SensorType.Power, HardwareUnits.Watts);
            AddSensor("SystemPower"       , SensorNameKey.SystemPowerTotal       , SensorType.Power, HardwareUnits.Watts);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of frame length.
        /// </summary>
        private const int FrameLength = 69;

        /// <summary>
        /// Defines the expected size of read length.
        /// </summary>
        private const int ReadLength  = 207;

        /// <summary>
        /// Stores the known start command entries used by this component.
        /// </summary>
        private static readonly byte[] s_startCommand = { 0xCA, 0xAC, 0xBD, 0x90 };

        /// <summary>
        /// Stores the stream state associated with this instance.
        /// </summary>
        private ISerialPSUStream _stream;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override void Dispose()
        {
            _stream?.Dispose();

            _stream = null;
        }

        /// <inheritdoc/>
        public override bool Initialize()
        {
            _stream = Open(921600, true, uint.MaxValue);

            return _stream != null;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            ClearSensorValues();

            if (_stream == null)
            {
                _stream = Open(921600, true, uint.MaxValue);
            }

            if (_stream == null || !_stream.Purge())
            {
                Dispose();

                return false;
            }

            // Give the adapter a short quiet period after purging before starting the high-speed request sequence.
            Thread.Sleep(10);

            if (!_stream.Write(s_startCommand, Options.IOTimeoutMilliseconds, out var bytesWritten)
             || bytesWritten != s_startCommand.Length)
            {
                Dispose();

                return false;
            }

            Thread.Sleep(10);

            if (!_stream.ReadAtLeast(FrameLength, ReadLength, Options.IOTimeoutMilliseconds, out var data))
            {
                Dispose();

                return false;
            }

            var frameOffset = FindFrame(data);

            if (frameOffset < 0)
            {
                return false;
            }

            var powers = new double[13];

            // Decode voltage and current for every rail channel and accumulate its computed power.
            for (int channel = 0; channel < 13; ++channel)
            {
                int offset     = frameOffset + 4 + channel * 5;
                var rawVoltage = ReadUInt16BigEndian(data, offset);

                if (rawVoltage < 50)
                {
                    continue;
                }

                var    rawCurrent = data.ToUInt24BigEndian(offset + 2);
                double voltage    = rawVoltage / 1000.0;
                double current    = rawCurrent / 1000.0;
                double power      = voltage * current;

                powers[channel] = power;

                SetSensorValue("Channel" + (channel + 1) + "Voltage", voltage);
                SetSensorValue("Channel" + (channel + 1) + "Current", current);
                SetSensorValue("Channel" + (channel + 1) + "Power"  , power  );
            }

            var auxiliary      = ResolveAtxAuxiliaryPower(powers, GetValidatedVoltage(data, frameOffset, 4));
            var atx            = powers[ 3] + powers[ 2] + powers[0] + auxiliary;
            var eps            = powers[ 7] + powers[ 4] + powers[6];
            var pcieSlot       = powers[11] + powers[10];
            var pcieConnectors = powers[12] + powers[ 9] + powers[8];

            SetSensorValue("ATXPower"          , atx                                  );
            SetSensorValue("EPSPower"          , eps                                  );
            SetSensorValue("PCIeSlotPower"     , pcieSlot                             );
            SetSensorValue("PCIeConnectorPower", pcieConnectors                       );
            SetSensorValue("GPUPower"          , pcieSlot + pcieConnectors            );
            SetSensorValue("SystemPower"       , atx + eps + pcieSlot + pcieConnectors);

            return true;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves validated voltage.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="frameOffset">The frame offset used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>The requested validated voltage.</returns>
        internal static ushort GetValidatedVoltage(byte[] data, int frameOffset, int channel)
        {
            var rawVoltage = GetVoltage(data, frameOffset, channel);

            return rawVoltage < 50 ? (ushort)0 : rawVoltage;
        }

        /// <summary>
        /// Resolves atx auxiliary power.
        /// </summary>
        /// <param name="powers">The powers used by the operation.</param>
        /// <param name="channel5Voltage">The channel 5 voltage used by the operation.</param>
        /// <returns>The resolved atx auxiliary power value.</returns>
        internal static double ResolveAtxAuxiliaryPower(double[] powers, ushort channel5Voltage)
        {
            if (powers[0] > 1.0)
            {
                return powers[1];
            }

            if (powers[3] != 0.0 || channel5Voltage <= 5)
            {
                return 0.0;
            }

            return powers[5];
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes find frame for the high speed serial PSU device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>The value produced by find frame.</returns>
        private static int FindFrame(byte[] data)
        {
            for (int i = 0; i <= data.Length - FrameLength; ++i)
            {
                if (data[i] == 0xCA && data[i + 1] == 0xAC)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Retrieves voltage.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="frameOffset">The frame offset used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>The requested voltage.</returns>
        private static ushort GetVoltage(byte[] data, int frameOffset, int channel)
        {
            int offset = frameOffset + 4 + channel * 5;

            return data.ToUInt16BigEndian(offset);
        }

        #endregion
    }
}
