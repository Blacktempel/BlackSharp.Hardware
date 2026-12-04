// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Display.Interop.Windows.Structures
{
    /// <summary>
    /// Represents physical data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct PhysicalMonitor
    {
        #region Fields

        /// <summary>
        /// Carries the handle value exchanged with the native API.
        /// </summary>
        public IntPtr Handle;

        /// <summary>
        /// Carries the description value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;

        #endregion
    }
}
