// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library memory info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct AmdDisplayLibraryMemoryInfo
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of memory size.
        /// </summary>
        public long MemorySize;

        /// <summary>
        /// Carries the memory type value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = AmdDisplayLibraryNativeMethods.MaxPath)]
        public string MemoryType;

        /// <summary>
        /// Carries the memory bandwidth value exchanged with the native API.
        /// </summary>
        public long MemoryBandwidth;

        /// <summary>
        /// Defines the expected size of hyper memory size.
        /// </summary>
        public long HyperMemorySize;

        /// <summary>
        /// Defines the expected size of invisible memory size.
        /// </summary>
        public long InvisibleMemorySize;

        /// <summary>
        /// Defines the expected size of visible memory size.
        /// </summary>
        public long VisibleMemorySize;

        /// <summary>
        /// Carries the VRAM vendor revision ID value exchanged with the native API.
        /// </summary>
        public long VramVendorRevisionID;

        /// <summary>
        /// Carries the memory bandwidth X 2 value exchanged with the native API.
        /// </summary>
        public long MemoryBandwidthX2;

        /// <summary>
        /// Carries the memory bit rate X 2 value exchanged with the native API.
        /// </summary>
        public long MemoryBitRateX2;

        #endregion
    }
}
