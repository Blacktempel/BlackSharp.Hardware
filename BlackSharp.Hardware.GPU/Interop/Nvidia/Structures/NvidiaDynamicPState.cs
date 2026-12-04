// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA dynamic P state data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaDynamicPState
    {
        #region Fields

        /// <summary>
        /// Carries the is present value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool IsPresent;

        /// <summary>
        /// Carries the percentage value exchanged with the native API.
        /// </summary>
        public int Percentage;

        #endregion
    }
}
