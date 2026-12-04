// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA usages entry data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaUsagesEntry
    {
        #region Fields

        /// <summary>
        /// Carries the is present value exchanged with the native API.
        /// </summary>
        public uint           IsPresent;

        /// <summary>
        /// Carries the percentage value exchanged with the native API.
        /// </summary>
        public uint           Percentage;

        /// <summary>
        /// Carries the reserved 1 value exchanged with the native API.
        /// </summary>
        private readonly uint _reserved1;

        /// <summary>
        /// Carries the reserved 2 value exchanged with the native API.
        /// </summary>
        private readonly uint _reserved2;

        #endregion
    }
}
