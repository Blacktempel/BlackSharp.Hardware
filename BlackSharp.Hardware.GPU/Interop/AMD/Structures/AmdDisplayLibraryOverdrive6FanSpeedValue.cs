// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library Overdrive6 fan speed value data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryOverdrive6FanSpeedValue
    {
        #region Fields

        /// <summary>
        /// Carries the speed type value exchanged with the native API.
        /// </summary>
        public int SpeedType;

        /// <summary>
        /// Carries the fan speed percent value exchanged with the native API.
        /// </summary>
        public int FanSpeedPercent;

        /// <summary>
        /// Carries the fan speed RPM value exchanged with the native API.
        /// </summary>
        public int FanSpeedRpm;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        public int Reserved;

        #endregion
    }
}
