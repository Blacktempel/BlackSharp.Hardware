// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management memory state data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementMemoryState
    {
        #region Fields

        /// <summary>
        /// Carries the stype value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementStructureType Stype;

        /// <summary>
        /// Carries the P next value exchanged with the native API.
        /// </summary>
        public IntPtr                             PNext;

        /// <summary>
        /// Carries the health value exchanged with the native API.
        /// </summary>
        public int                                Health;

        /// <summary>
        /// Carries the free value exchanged with the native API.
        /// </summary>
        public ulong                              Free;

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public ulong                              Size;

        #endregion
    }
}
