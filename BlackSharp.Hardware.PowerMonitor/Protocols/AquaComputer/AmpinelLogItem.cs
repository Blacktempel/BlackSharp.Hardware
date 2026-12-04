// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the AMPINEL log item implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AmpinelLogItem
    {
        #region Properties

        /// <summary>
        /// Gets or sets the time.
        /// </summary>
        public uint Time { get; set; }

        /// <summary>
        /// Gets or sets the item identifier.
        /// </summary>
        public byte ItemID { get; set; }

        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public byte EventID { get; set; }

        /// <summary>
        /// Gets or sets the alarm level.
        /// </summary>
        public short AlarmLevel { get; set; }

        /// <summary>
        /// Gets or sets the current total.
        /// </summary>
        public short CurrentTotal { get; set; }

        /// <summary>
        /// Gets or sets the current deviation.
        /// </summary>
        public short CurrentDeviation { get; set; }

        /// <summary>
        /// Gets or sets the peak current.
        /// </summary>
        public short PeakCurrent { get; set; }

        /// <summary>
        /// Gets or sets the hotspot temperature.
        /// </summary>
        public short HotspotTemperature { get; set; }

        /// <summary>
        /// Gets or sets the alarm 1.
        /// </summary>
        public uint Alarm1 { get; set; }

        /// <summary>
        /// Gets or sets the alarm 2.
        /// </summary>
        public uint Alarm2 { get; set; }

        #endregion
    }
}
