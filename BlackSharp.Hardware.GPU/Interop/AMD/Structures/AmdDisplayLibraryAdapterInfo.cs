// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library adapter info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct AmdDisplayLibraryAdapterInfo
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public int Size;

        /// <summary>
        /// Carries the adapter index value exchanged with the native API.
        /// </summary>
        public int AdapterIndex;

        /// <summary>
        /// Carries the UDID value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = AmdDisplayLibraryNativeMethods.MaxPath)]
        public string UDID;

        /// <summary>
        /// Carries the bus number value exchanged with the native API.
        /// </summary>
        public int BusNumber;

        /// <summary>
        /// Carries the device number value exchanged with the native API.
        /// </summary>
        public int DeviceNumber;

        /// <summary>
        /// Carries the function number value exchanged with the native API.
        /// </summary>
        public int FunctionNumber;

        /// <summary>
        /// Carries the vendor ID value exchanged with the native API.
        /// </summary>
        public int VendorID;

        /// <summary>
        /// Carries the adapter name value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = AmdDisplayLibraryNativeMethods.MaxPath)]
        public string AdapterName;

        /// <summary>
        /// Carries the display name value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = AmdDisplayLibraryNativeMethods.MaxPath)]
        public string DisplayName;

        /// <summary>
        /// Carries the present value exchanged with the native API.
        /// </summary>
        public int Present;

        /// <summary>
        /// Carries the exist value exchanged with the native API.
        /// </summary>
        public int Exist;

        /// <summary>
        /// Carries the driver path value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = AmdDisplayLibraryNativeMethods.MaxPath)]
        public string DriverPath;

        /// <summary>
        /// Carries the driver path ext value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = AmdDisplayLibraryNativeMethods.MaxPath)]
        public string DriverPathExt;

        /// <summary>
        /// Carries the PnP string value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = AmdDisplayLibraryNativeMethods.MaxPath)]
        public string PNPString;

        /// <summary>
        /// Carries the OS display index value exchanged with the native API.
        /// </summary>
        public int OSDisplayIndex;

        #endregion
    }
}
