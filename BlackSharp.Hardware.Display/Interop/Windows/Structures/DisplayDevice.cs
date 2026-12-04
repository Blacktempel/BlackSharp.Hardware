// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Display.Interop.Windows.Structures
{
    /// <summary>
    /// Represents display device data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DisplayDevice
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public int Size;

        /// <summary>
        /// Carries the device name value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;

        /// <summary>
        /// Carries the device string value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;

        /// <summary>
        /// Carries the state flags value exchanged with the native API.
        /// </summary>
        public uint   StateFlags;

        /// <summary>
        /// Carries the device ID value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceID;

        /// <summary>
        /// Carries the device key value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;

        #endregion
    }
}
