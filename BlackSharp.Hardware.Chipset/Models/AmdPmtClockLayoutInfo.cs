// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Chipset.Models
{
    /// <summary>
    /// Provides the AMD PMT clock layout info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class AmdPmtClockLayoutInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdPmtClockLayoutInfo"/> class.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="tableLength">The table length used by the operation.</param>
        /// <param name="infinityFabricClockOffset">The infinity fabric clock offset used by the operation.</param>
        /// <param name="memoryControllerClockOffset">The memory controller clock offset used by the operation.</param>
        /// <param name="memoryClockOffset">The memory clock offset used by the operation.</param>
        internal AmdPmtClockLayoutInfo(
            uint version,
            int tableLength,
            int infinityFabricClockOffset,
            int memoryControllerClockOffset,
            int memoryClockOffset)
        {
            Version                     = version;
            TableLength                 = tableLength;
            InfinityFabricClockOffset   = infinityFabricClockOffset;
            MemoryControllerClockOffset = memoryControllerClockOffset;
            MemoryClockOffset           = memoryClockOffset;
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
        /// Gets the infinity fabric clock offset.
        /// </summary>
        public int InfinityFabricClockOffset { get; }

        /// <summary>
        /// Gets the memory controller clock offset.
        /// </summary>
        public int MemoryControllerClockOffset { get; }

        /// <summary>
        /// Gets the memory clock offset.
        /// </summary>
        public int MemoryClockOffset { get; }

        #endregion
    }
}
