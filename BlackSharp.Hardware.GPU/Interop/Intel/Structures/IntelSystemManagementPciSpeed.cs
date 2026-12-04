// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management PCI speed data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementPciSpeed
    {
        #region Fields

        /// <summary>
        /// Carries the gen value exchanged with the native API.
        /// </summary>
        public int  Gen;

        /// <summary>
        /// Carries the width value exchanged with the native API.
        /// </summary>
        public int  Width;

        /// <summary>
        /// Carries the max bandwidth value exchanged with the native API.
        /// </summary>
        public long MaxBandwidth;

        #endregion
    }
}
