// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the AMD PMT layout info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class AmdPmtLayoutInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdPmtLayoutInfo"/> class.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="tableLength">The table length used by the operation.</param>
        /// <param name="socTemperatureCount">The soc temperature count used by the operation.</param>
        /// <param name="ccdTemperatureCount">The ccd temperature count used by the operation.</param>
        /// <param name="l3Count">The l 3 count used by the operation.</param>
        /// <param name="coreCount">The core count used by the operation.</param>
        /// <param name="socTemperatureOffset">The soc temperature offset used by the operation.</param>
        /// <param name="ccdTemperatureOffset">The ccd temperature offset used by the operation.</param>
        /// <param name="l3PowerOffset">The l 3 power offset used by the operation.</param>
        /// <param name="l3TemperatureOffset">The l 3 temperature offset used by the operation.</param>
        /// <param name="l3ClockOffset">The l 3 clock offset used by the operation.</param>
        /// <param name="corePowerOffset">The core power offset used by the operation.</param>
        /// <param name="coreTemperatureOffset">The core temperature offset used by the operation.</param>
        /// <param name="coreClockOffset">The core clock offset used by the operation.</param>
        /// <param name="coreVoltageOffset">The byte offset of the core voltage array. Zero indicates an absent array.</param>
        internal AmdPmtLayoutInfo(
            uint version,
            int tableLength,
            int socTemperatureCount,
            int ccdTemperatureCount,
            int l3Count,
            int coreCount,
            int socTemperatureOffset,
            int ccdTemperatureOffset,
            int l3PowerOffset,
            int l3TemperatureOffset,
            int l3ClockOffset,
            int corePowerOffset,
            int coreTemperatureOffset,
            int coreClockOffset,
            int coreVoltageOffset = 0)
        {
            Version               = version;
            TableLength           = tableLength;
            SocTemperatureCount   = socTemperatureCount;
            CcdTemperatureCount   = ccdTemperatureCount;
            L3Count               = l3Count;
            CoreCount             = coreCount;
            SocTemperatureOffset  = socTemperatureOffset;
            CcdTemperatureOffset  = ccdTemperatureOffset;
            L3PowerOffset         = l3PowerOffset;
            L3TemperatureOffset   = l3TemperatureOffset;
            L3ClockOffset         = l3ClockOffset;
            CorePowerOffset       = corePowerOffset;
            CoreTemperatureOffset = coreTemperatureOffset;
            CoreClockOffset       = coreClockOffset;
            CoreVoltageOffset     = coreVoltageOffset;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the version.
        /// </summary>
        public uint Version { get; }

        /// <summary>
        /// Gets the table length.
        /// </summary>
        public int TableLength { get; }

        /// <summary>
        /// Gets the soc temperature count.
        /// </summary>
        public int SocTemperatureCount { get; }

        /// <summary>
        /// Gets the ccd temperature count.
        /// </summary>
        public int CcdTemperatureCount { get; }

        /// <summary>
        /// Gets the L 3 count.
        /// </summary>
        public int L3Count { get; }

        /// <summary>
        /// Gets the core count.
        /// </summary>
        public int CoreCount { get; }

        /// <summary>
        /// Gets the soc temperature offset.
        /// </summary>
        public int SocTemperatureOffset { get; }

        /// <summary>
        /// Gets the ccd temperature offset.
        /// </summary>
        public int CcdTemperatureOffset { get; }

        /// <summary>
        /// Gets the L 3 power offset.
        /// </summary>
        public int L3PowerOffset { get; }

        /// <summary>
        /// Gets the L 3 temperature offset.
        /// </summary>
        public int L3TemperatureOffset { get; }

        /// <summary>
        /// Gets the L 3 clock offset.
        /// </summary>
        public int L3ClockOffset { get; }

        /// <summary>
        /// Gets the core power offset.
        /// </summary>
        public int CorePowerOffset { get; }

        /// <summary>
        /// Gets the core temperature offset.
        /// </summary>
        public int CoreTemperatureOffset { get; }

        /// <summary>
        /// Gets the core clock offset.
        /// </summary>
        public int CoreClockOffset { get; }

        /// <summary>
        /// Gets the byte offset of the core voltage array. Zero indicates an absent array.
        /// </summary>
        public int CoreVoltageOffset { get; }

        #endregion
    }
}
