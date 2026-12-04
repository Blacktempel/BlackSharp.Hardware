// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory controller snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryControllerSnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryControllerSnapshot"/> class.
        /// </summary>
        /// <param name="memoryClockHz">The memory clock hz used by the operation.</param>
        /// <param name="memoryEffectiveClockHz">The memory effective clock hz used by the operation.</param>
        /// <param name="memoryClockRatio">The memory clock ratio used by the operation.</param>
        /// <param name="memoryReferenceClockHz">The memory reference clock hz used by the operation.</param>
        /// <param name="memoryControllerClockHz">The memory controller clock hz used by the operation.</param>
        /// <param name="memoryControllerClockRatio">The memory controller clock ratio used by the operation.</param>
        /// <param name="memoryControllerReferenceClockHz">
        /// The memory controller reference clock hz used by the operation.
        /// </param>
        /// <param name="infinityFabricClockHz">The infinity fabric clock hz used by the operation.</param>
        /// <param name="uncoreClockHz">The uncore clock hz used by the operation.</param>
        /// <param name="gearMode">The gear mode used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="timestampUtc">The timestamp utc used by the operation.</param>
        public MemoryControllerSnapshot(
            double? memoryClockHz,
            double? memoryEffectiveClockHz,
            double? memoryClockRatio,
            double? memoryReferenceClockHz,
            double? memoryControllerClockHz,
            double? memoryControllerClockRatio,
            double? memoryControllerReferenceClockHz,
            double? infinityFabricClockHz,
            double? uncoreClockHz,
            int? gearMode,
            string source,
            DateTime timestampUtc)
        {
            MemoryClockHz                    = memoryClockHz;
            MemoryEffectiveClockHz           = memoryEffectiveClockHz;
            MemoryClockRatio                 = memoryClockRatio;
            MemoryReferenceClockHz           = memoryReferenceClockHz;
            MemoryControllerClockHz          = memoryControllerClockHz;
            MemoryControllerClockRatio       = memoryControllerClockRatio;
            MemoryControllerReferenceClockHz = memoryControllerReferenceClockHz;
            InfinityFabricClockHz            = infinityFabricClockHz;
            UncoreClockHz                    = uncoreClockHz;
            GearMode                         = gearMode;
            Source                           = source ?? string.Empty;
            TimestampUtc                     = timestampUtc;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the memory clock hz.
        /// </summary>
        public double? MemoryClockHz { get; }

        /// <summary>
        /// Gets the memory effective clock hz.
        /// </summary>
        public double? MemoryEffectiveClockHz { get; }

        /// <summary>
        /// Gets the memory clock ratio.
        /// </summary>
        public double? MemoryClockRatio { get; }

        /// <summary>
        /// Gets the memory reference clock hz.
        /// </summary>
        public double? MemoryReferenceClockHz { get; }

        /// <summary>
        /// Gets the memory controller clock hz.
        /// </summary>
        public double? MemoryControllerClockHz { get; }

        /// <summary>
        /// Gets the memory controller clock ratio.
        /// </summary>
        public double? MemoryControllerClockRatio { get; }

        /// <summary>
        /// Gets the memory controller reference clock hz.
        /// </summary>
        public double? MemoryControllerReferenceClockHz { get; }

        /// <summary>
        /// Gets the infinity fabric clock hz.
        /// </summary>
        public double? InfinityFabricClockHz { get; }

        /// <summary>
        /// Gets the uncore clock hz.
        /// </summary>
        public double? UncoreClockHz { get; }

        /// <summary>
        /// Gets the gear mode.
        /// </summary>
        public int? GearMode { get; }

        /// <summary>
        /// Gets the source.
        /// </summary>
        public string Source { get; }

        /// <summary>
        /// Gets the timestamp utc.
        /// </summary>
        public DateTime TimestampUtc { get; }

        /// <summary>
        /// Gets a value indicating whether this instance has any data.
        /// </summary>
        public bool HasAnyData =>
            MemoryClockHz.HasValue
         || MemoryEffectiveClockHz.HasValue
         || MemoryClockRatio.HasValue
         || MemoryReferenceClockHz.HasValue
         || MemoryControllerClockHz.HasValue
         || MemoryControllerClockRatio.HasValue
         || MemoryControllerReferenceClockHz.HasValue
         || InfinityFabricClockHz.HasValue
         || UncoreClockHz.HasValue
         || GearMode.HasValue;

        #endregion
    }
}
