// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory module snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryModuleSnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryModuleSnapshot"/> class.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <param name="staticData">The static data used by the operation.</param>
        /// <param name="volatileData">The volatile data used by the operation.</param>
        /// <param name="SPDDump">The SPD dump used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="location"/> is <see langword="null"/>.
        /// </exception>
        public MemoryModuleSnapshot(
            MemoryModuleLocation location,
            MemoryType memoryType,
            MemoryStaticData staticData,
            MemoryVolatileData volatileData,
            byte[] SPDDump)
        {
            Location = location ?? throw new ArgumentNullException(nameof(location));

            MemoryType = memoryType;

            StaticData = staticData ?? throw new ArgumentNullException(nameof(staticData));

            VolatileData = volatileData ?? new MemoryVolatileData();
            _SPDDump     = SPDDump != null ? (byte[])SPDDump.Clone() : Array.Empty<byte>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known SPD dump entries used by this component.
        /// </summary>
        private readonly byte[] _SPDDump;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the location.
        /// </summary>
        public MemoryModuleLocation Location { get; }

        /// <summary>
        /// Gets the memory type.
        /// </summary>
        public MemoryType MemoryType { get; }

        /// <summary>
        /// Gets the static data.
        /// </summary>
        public MemoryStaticData StaticData { get; }

        /// <summary>
        /// Gets or sets the volatile data.
        /// </summary>
        public MemoryVolatileData VolatileData { get; private set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes dump SPD for the memory module snapshot component.
        /// </summary>
        /// <returns>The dump SPD entries.</returns>
        public byte[] DumpSPD()
        {
            return (byte[])_SPDDump.Clone();
        }

        /// <summary>
        /// Updates volatile data.
        /// </summary>
        /// <param name="volatileData">The volatile data used by the operation.</param>
        public void UpdateVolatileData(MemoryVolatileData volatileData)
        {
            VolatileData = MemoryVolatileDataMerger.MergeProbeAndRefresh(VolatileData, volatileData);
        }

        #endregion
    }
}
