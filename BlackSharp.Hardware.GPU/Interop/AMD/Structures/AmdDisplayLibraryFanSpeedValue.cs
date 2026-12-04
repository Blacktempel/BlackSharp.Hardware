// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library fan speed value data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryFanSpeedValue
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public int Size;

        /// <summary>
        /// Carries the speed type value exchanged with the native API.
        /// </summary>
        public int SpeedType;

        /// <summary>
        /// Carries the fan speed value exchanged with the native API.
        /// </summary>
        public int FanSpeed;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public int Flags;

        #endregion
    }
}
