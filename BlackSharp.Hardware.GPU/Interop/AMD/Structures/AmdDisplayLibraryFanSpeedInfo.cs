// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library fan speed info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryFanSpeedInfo
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public int Size;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public int Flags;

        /// <summary>
        /// Carries the min percent value exchanged with the native API.
        /// </summary>
        public int MinPercent;

        /// <summary>
        /// Carries the max percent value exchanged with the native API.
        /// </summary>
        public int MaxPercent;

        /// <summary>
        /// Carries the min RPM value exchanged with the native API.
        /// </summary>
        public int MinRpm;

        /// <summary>
        /// Carries the max RPM value exchanged with the native API.
        /// </summary>
        public int MaxRpm;

        #endregion
    }
}
