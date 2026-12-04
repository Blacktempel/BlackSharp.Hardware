// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA cooler level data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaCoolerLevel
    {
        #region Fields

        /// <summary>
        /// Carries the level value exchanged with the native API.
        /// </summary>
        public int                Level;

        /// <summary>
        /// Carries the policy value exchanged with the native API.
        /// </summary>
        public NvidiaCoolerPolicy Policy;

        #endregion
    }
}
