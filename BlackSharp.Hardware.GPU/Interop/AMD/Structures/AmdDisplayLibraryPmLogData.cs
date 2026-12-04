// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library pm log data data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryPmLogData
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint  Version;

        /// <summary>
        /// Carries the active sample rate value exchanged with the native API.
        /// </summary>
        public uint  ActiveSampleRate;

        /// <summary>
        /// Carries the last updated value exchanged with the native API.
        /// </summary>
        public ulong LastUpdated;

        /// <summary>
        /// Stores the known values entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = AmdDisplayLibraryNativeMethods.MaxPmLogSensors * 2)]
        public uint[] Values;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public uint[] Reserved;

        #endregion
    }
}
