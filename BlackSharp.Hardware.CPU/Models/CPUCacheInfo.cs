// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the CPU cache info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class CPUCacheInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUCacheInfo"/> class.
        /// </summary>
        /// <param name="level">The level used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="sizeBytes">The size bytes used by the operation.</param>
        /// <param name="lineSize">The line size used by the operation.</param>
        /// <param name="ways">The ways used by the operation.</param>
        /// <param name="sets">The sets used by the operation.</param>
        /// <param name="sharedLogicalProcessorCount">The shared logical processor count used by the operation.</param>
        /// <param name="rawCoreType">The raw core type used by the operation.</param>
        internal CPUCacheInfo(
            int level,
            CPUCacheType type,
            long sizeBytes,
            int lineSize,
            int ways,
            int sets,
            int sharedLogicalProcessorCount,
            byte rawCoreType)
        {
            Level                       = level;
            Type                        = type;
            SizeBytes                   = sizeBytes;
            LineSize                    = lineSize;
            Ways                        = ways;
            Sets                        = sets;
            SharedLogicalProcessorCount = sharedLogicalProcessorCount;
            RawCoreType                 = rawCoreType;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the level.
        /// </summary>
        public int Level { get; }

        /// <summary>
        /// Gets the type.
        /// </summary>
        public CPUCacheType Type { get; }

        /// <summary>
        /// Gets the size bytes.
        /// </summary>
        public long SizeBytes { get; }

        /// <summary>
        /// Gets the line size.
        /// </summary>
        public int LineSize { get; }

        /// <summary>
        /// Gets the ways.
        /// </summary>
        public int Ways { get; }

        /// <summary>
        /// Gets the sets.
        /// </summary>
        public int Sets { get; }

        /// <summary>
        /// Gets the shared logical processor count.
        /// </summary>
        public int SharedLogicalProcessorCount { get; }

        /// <summary>
        /// Gets the raw core type.
        /// </summary>
        public byte RawCoreType { get; }

        /// <summary>
        /// Gets the core type.
        /// </summary>
        public CPUCoreType CoreType => Enum.IsDefined(typeof(CPUCoreType), RawCoreType) ? (CPUCoreType)RawCoreType : CPUCoreType.Unknown;

        #endregion
    }
}
