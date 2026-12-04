// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA volt rails status data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 0x4C)]
    internal struct NvidiaVoltRailsStatus
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x00)]
        public uint Version;

        /// <summary>
        /// Carries the core microvolts value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x28)]
        public uint CoreMicrovolts;

        /// <summary>
        /// Carries the core microvolts high value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x2C)]
        public uint CoreMicrovoltsHigh;

        #endregion
    }
}
