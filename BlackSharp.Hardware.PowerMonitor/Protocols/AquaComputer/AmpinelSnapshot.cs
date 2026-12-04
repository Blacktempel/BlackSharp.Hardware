// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the AMPINEL snapshot implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AmpinelSnapshot
    {
        #region Properties

        /// <summary>
        /// Gets or sets the device info.
        /// </summary>
        public AmpinelDeviceInfo DeviceInfo { get; set; }

        /// <summary>
        /// Gets or sets the device clock.
        /// </summary>
        public AmpinelTime DeviceClock { get; set; }

        /// <summary>
        /// Gets or sets the settings changed.
        /// </summary>
        public byte SettingsChanged { get; set; }

        /// <summary>
        /// Gets or sets the profile identifier.
        /// </summary>
        public byte ProfileID { get; set; }

        /// <summary>
        /// Gets or sets the sensors associated with this instance.
        /// </summary>
        public AmpinelSensorItem[] Sensors { get; set; }

        /// <summary>
        /// Gets or sets the current low pass associated with this instance.
        /// </summary>
        public short[] CurrentLowPass { get; set; }

        /// <summary>
        /// Gets or sets the voltage in low pass associated with this instance.
        /// </summary>
        public short[] VoltageInLowPass { get; set; }

        /// <summary>
        /// Gets or sets the voltage out low pass associated with this instance.
        /// </summary>
        public short[] VoltageOutLowPass { get; set; }

        /// <summary>
        /// Gets or sets the power low pass associated with this instance.
        /// </summary>
        public short[] PowerLowPass { get; set; }

        /// <summary>
        /// Gets or sets the power loss low pass associated with this instance.
        /// </summary>
        public short[] PowerLossLowPass { get; set; }

        /// <summary>
        /// Gets or sets the mosfet resistance associated with this instance.
        /// </summary>
        public short[] MosfetResistance { get; set; }

        /// <summary>
        /// Gets or sets the input pin states associated with this instance.
        /// </summary>
        public byte[] InputPinStates { get; set; }

        /// <summary>
        /// Gets or sets the output pin states associated with this instance.
        /// </summary>
        public byte[] OutputPinStates { get; set; }

        /// <summary>
        /// Gets or sets the power total low pass.
        /// </summary>
        public short PowerTotalLowPass { get; set; }

        /// <summary>
        /// Gets or sets the current total low pass.
        /// </summary>
        public short CurrentTotalLowPass { get; set; }

        /// <summary>
        /// Gets or sets the current deviation low pass.
        /// </summary>
        public short CurrentDeviationLowPass { get; set; }

        /// <summary>
        /// Gets or sets the power loss total low pass.
        /// </summary>
        public short PowerLossTotalLowPass { get; set; }

        /// <summary>
        /// Gets or sets the voltage in average.
        /// </summary>
        public short VoltageInAverage { get; set; }

        /// <summary>
        /// Gets or sets the power total maximum.
        /// </summary>
        public short PowerTotalMaximum { get; set; }

        /// <summary>
        /// Gets or sets the current total maximum.
        /// </summary>
        public short CurrentTotalMaximum { get; set; }

        /// <summary>
        /// Gets or sets the hotspot maximum.
        /// </summary>
        public short HotspotMaximum { get; set; }

        /// <summary>
        /// Gets or sets the temperature connector in.
        /// </summary>
        public short TemperatureConnectorIn { get; set; }

        /// <summary>
        /// Gets or sets the temperature connector out.
        /// </summary>
        public short TemperatureConnectorOut { get; set; }

        /// <summary>
        /// Gets or sets the temperature pcb 1.
        /// </summary>
        public short TemperaturePcb1 { get; set; }

        /// <summary>
        /// Gets or sets the temperature pcb 2.
        /// </summary>
        public short TemperaturePcb2 { get; set; }

        /// <summary>
        /// Gets or sets the temperature external.
        /// </summary>
        public short TemperatureExternal { get; set; }

        /// <summary>
        /// Gets or sets the temperature hotspot.
        /// </summary>
        public short TemperatureHotspot { get; set; }

        /// <summary>
        /// Gets or sets the temperature hotspot pcb.
        /// </summary>
        public short TemperatureHotspotPcb { get; set; }

        /// <summary>
        /// Gets or sets the control mode.
        /// </summary>
        public ushort ControlMode { get; set; }

        /// <summary>
        /// Gets or sets the sensor mode.
        /// </summary>
        public ushort SensorMode { get; set; }

        /// <summary>
        /// Gets or sets the balance power limit.
        /// </summary>
        public short BalancePowerLimit { get; set; }

        /// <summary>
        /// Gets or sets the balance power limit current.
        /// </summary>
        public short BalancePowerLimitCurrent { get; set; }

        /// <summary>
        /// Gets or sets the alarm 1.
        /// </summary>
        public uint Alarm1 { get; set; }

        /// <summary>
        /// Gets or sets the alarm 2.
        /// </summary>
        public uint Alarm2 { get; set; }

        /// <summary>
        /// Gets or sets the alarm buffer 1.
        /// </summary>
        public uint AlarmBuffer1 { get; set; }

        /// <summary>
        /// Gets or sets the alarm buffer 2.
        /// </summary>
        public uint AlarmBuffer2 { get; set; }

        /// <summary>
        /// Gets or sets the alarm level.
        /// </summary>
        public short AlarmLevel { get; set; }

        /// <summary>
        /// Gets or sets the alarm timer.
        /// </summary>
        public short AlarmTimer { get; set; }

        /// <summary>
        /// Gets or sets the last saved log.
        /// </summary>
        public AmpinelLogItem LastSavedLog { get; set; }

        /// <summary>
        /// Gets or sets the log associated with this instance.
        /// </summary>
        public AmpinelLogItem[] Log { get; set; }

        /// <summary>
        /// Gets or sets the counter associated with this instance.
        /// </summary>
        public ushort[] Counter { get; set; }

        /// <summary>
        /// Gets or sets the transport trailer associated with this instance.
        /// </summary>
        public byte[] TransportTrailer { get; set; }

        #endregion
    }
}
