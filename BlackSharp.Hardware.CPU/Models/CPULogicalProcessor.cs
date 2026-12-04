// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the CPU logical processor implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class CPULogicalProcessor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPULogicalProcessor"/> class.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="globalIndex">The global index used by the operation.</param>
        /// <param name="x2ApicID">The x 2 apic identifier.</param>
        /// <param name="packageID">The package identifier.</param>
        /// <param name="dieID">The die identifier.</param>
        /// <param name="tileID">The tile identifier.</param>
        /// <param name="moduleID">The module identifier.</param>
        /// <param name="nodeID">The node identifier.</param>
        /// <param name="coreID">The core identifier.</param>
        /// <param name="threadID">The thread identifier.</param>
        /// <param name="rawCoreType">The raw core type used by the operation.</param>
        /// <param name="features">The features used by the operation.</param>
        internal CPULogicalProcessor(
            CPULogicalProcessorTarget target,
            int globalIndex,
            uint x2ApicID,
            int packageID,
            int dieID,
            int tileID,
            int moduleID,
            int nodeID,
            int coreID,
            int threadID,
            byte rawCoreType,
            CPUFeature features)
        {
            Target      = target;
            GlobalIndex = globalIndex;
            X2ApicID    = x2ApicID;
            PackageID   = packageID;
            DieID       = dieID;
            TileID      = tileID;
            ModuleID    = moduleID;
            NodeID      = nodeID;
            CoreID      = coreID;
            ThreadID    = threadID;
            RawCoreType = rawCoreType;
            Features    = features;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the target.
        /// </summary>
        public CPULogicalProcessorTarget Target { get; }

        /// <summary>
        /// Gets the global index.
        /// </summary>
        public int GlobalIndex { get; }

        /// <summary>
        /// Gets the X 2 apic identifier.
        /// </summary>
        public uint X2ApicID { get; }

        /// <summary>
        /// Gets the package identifier.
        /// </summary>
        public int PackageID { get; }

        /// <summary>
        /// Gets the die identifier.
        /// </summary>
        public int DieID { get; }

        /// <summary>
        /// Gets the tile identifier.
        /// </summary>
        public int TileID { get; }

        /// <summary>
        /// Gets the module identifier.
        /// </summary>
        public int ModuleID { get; }

        /// <summary>
        /// Gets the node identifier.
        /// </summary>
        public int NodeID { get; }

        /// <summary>
        /// Gets the core identifier.
        /// </summary>
        public int CoreID { get; }

        /// <summary>
        /// Gets the thread identifier.
        /// </summary>
        public int ThreadID { get; }

        /// <summary>
        /// Gets the raw core type.
        /// </summary>
        public byte RawCoreType { get; }

        /// <summary>
        /// Gets the core type.
        /// </summary>
        public CPUCoreType CoreType => Enum.IsDefined(typeof(CPUCoreType), RawCoreType) ? (CPUCoreType)RawCoreType : CPUCoreType.Unknown;

        /// <summary>
        /// Gets the features.
        /// </summary>
        public CPUFeature Features { get; }

        #endregion
    }
}
