// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control fan properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlFanProperties
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint Size;

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public byte Version;

        /// <summary>
        /// Carries the can control value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool CanControl;

        /// <summary>
        /// Carries the supported modes value exchanged with the native API.
        /// </summary>
        public uint SupportedModes;

        /// <summary>
        /// Carries the supported units value exchanged with the native API.
        /// </summary>
        public uint SupportedUnits;

        /// <summary>
        /// Carries the max RPM value exchanged with the native API.
        /// </summary>
        public int  MaxRpm;

        /// <summary>
        /// Carries the max points value exchanged with the native API.
        /// </summary>
        public int  MaxPoints;

        #endregion
    }
}
