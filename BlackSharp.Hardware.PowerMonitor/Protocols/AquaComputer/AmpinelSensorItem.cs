// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the AMPINEL sensor item implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AmpinelSensorItem
    {
        #region Properties

        /// <summary>
        /// Gets or sets the index.
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public LocalizedSensorName Name { get; set; }

        /// <summary>
        /// Gets or sets the unit code.
        /// </summary>
        public byte UnitCode { get; set; }

        /// <summary>
        /// Gets or sets the raw value.
        /// </summary>
        public short RawValue { get; set; }

        #endregion
    }
}
