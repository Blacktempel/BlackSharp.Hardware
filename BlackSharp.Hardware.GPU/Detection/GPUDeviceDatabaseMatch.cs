// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Provides the GPU device database match implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUDeviceDatabaseMatch
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUDeviceDatabaseMatch"/> class.
        /// </summary>
        /// <param name="entry">The entry used by the operation.</param>
        /// <param name="matchKind">The match kind used by the operation.</param>
        internal GPUDeviceDatabaseMatch(GPUDeviceDatabaseEntry entry, GPUDeviceDatabaseMatchKind matchKind)
        {
            Entry     = entry;
            MatchKind = matchKind;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the entry.
        /// </summary>
        public GPUDeviceDatabaseEntry Entry { get; }

        /// <summary>
        /// Gets the match kind.
        /// </summary>
        public GPUDeviceDatabaseMatchKind MatchKind { get; }

        #endregion
    }
}
