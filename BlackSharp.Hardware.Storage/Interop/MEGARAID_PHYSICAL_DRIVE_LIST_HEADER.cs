// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents MEGARAID PHYSICAL DRIVE LIST HEADER data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct MEGARAID_PHYSICAL_DRIVE_LIST_HEADER
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint Size;

        /// <summary>
        /// Defines the expected size of count.
        /// </summary>
        public uint Count;

        #endregion
    }
}
