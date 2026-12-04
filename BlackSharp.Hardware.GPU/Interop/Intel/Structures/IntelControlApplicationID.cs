// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control application ID data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlApplicationID
    {
        #region Fields

        /// <summary>
        /// Carries the data 1 value exchanged with the native API.
        /// </summary>
        public uint Data1;

        /// <summary>
        /// Carries the data 2 value exchanged with the native API.
        /// </summary>
        public ushort Data2;

        /// <summary>
        /// Carries the data 3 value exchanged with the native API.
        /// </summary>
        public ushort Data3;

        /// <summary>
        /// Stores the known data 4 entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] Data4;

        #endregion
    }
}
