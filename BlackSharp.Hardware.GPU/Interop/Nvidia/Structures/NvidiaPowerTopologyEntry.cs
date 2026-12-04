// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA power topology entry data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaPowerTopologyEntry
    {
        #region Fields

        /// <summary>
        /// Carries the domain value exchanged with the native API.
        /// </summary>
        public NvidiaPowerTopologyDomain Domain;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        private readonly uint            _reserved;

        /// <summary>
        /// Carries the power usage value exchanged with the native API.
        /// </summary>
        public uint                      PowerUsage;

        /// <summary>
        /// Carries the reserved 1 value exchanged with the native API.
        /// </summary>
        private readonly uint            _reserved1;

        #endregion
    }
}
