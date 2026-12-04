// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Identifies a physical GPU within a Windows logical display adapter.
    /// </summary>
    internal readonly struct WindowsGPUAdapterIdentity
    {
        #region Constructor

        /// <summary>
        /// Creates an identity from the Windows adapter LUID and its physical GPU index.
        /// </summary>
        /// <param name="luid">The logical display adapter LUID.</param>
        /// <param name="physicalIndex">The physical GPU index within the logical adapter.</param>
        public WindowsGPUAdapterIdentity(ulong luid, uint physicalIndex)
        {
            Luid          = luid;
            PhysicalIndex = physicalIndex;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the logical display adapter LUID.
        /// </summary>
        public ulong Luid { get; }

        /// <summary>
        /// Gets the GPU index within the logical adapter.
        /// </summary>
        public uint PhysicalIndex { get; }

        #endregion
    }
}
