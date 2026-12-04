// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the AMPINEL device information used by the hardware monitoring system.
    /// </summary>
    internal sealed class AmpinelDeviceInfo
    {
        #region Properties

        /// <summary>
        /// Gets or sets the report identifier.
        /// </summary>
        public byte ReportID { get; set; }

        /// <summary>
        /// Gets or sets the structure identifier.
        /// </summary>
        public ushort StructureID { get; set; }

        /// <summary>
        /// Gets or sets the serial number.
        /// </summary>
        public uint SerialNumber { get; set; }

        /// <summary>
        /// Gets or sets the hardware version.
        /// </summary>
        public ushort HardwareVersion { get; set; }

        /// <summary>
        /// Gets or sets the device type.
        /// </summary>
        public ushort DeviceType { get; set; }

        /// <summary>
        /// Gets or sets the bootloader version.
        /// </summary>
        public ushort BootloaderVersion { get; set; }

        /// <summary>
        /// Gets or sets the firmware version.
        /// </summary>
        public ushort FirmwareVersion { get; set; }

        /// <summary>
        /// Gets or sets the system state.
        /// </summary>
        public uint SystemState { get; set; }

        /// <summary>
        /// Gets or sets the feature unlock.
        /// </summary>
        public byte FeatureUnlock { get; set; }

        /// <summary>
        /// Gets or sets the device time.
        /// </summary>
        public uint DeviceTime { get; set; }

        /// <summary>
        /// Gets or sets the power up count.
        /// </summary>
        public uint PowerUpCount { get; set; }

        /// <summary>
        /// Gets or sets the runtime total.
        /// </summary>
        public uint RuntimeTotal { get; set; }

        /// <summary>
        /// Gets or sets the time since last key press.
        /// </summary>
        public ushort TimeSinceLastKeyPress { get; set; }

        /// <summary>
        /// Gets or sets the language.
        /// </summary>
        public byte Language { get; set; }

        /// <summary>
        /// Gets or sets the timestamp.
        /// </summary>
        public uint Timestamp { get; set; }

        #endregion
    }
}
