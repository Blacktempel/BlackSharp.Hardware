// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Battery.Interop.Structures
{
    /// <summary>
    /// Represents battery query information data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct BatteryQueryInformation
    {
        #region Fields

        /// <summary>
        /// Carries the battery tag value exchanged with the native API.
        /// </summary>
        public uint                         BatteryTag;

        /// <summary>
        /// Carries the information level value exchanged with the native API.
        /// </summary>
        public BatteryQueryInformationLevel InformationLevel;

        /// <summary>
        /// Carries the at rate value exchanged with the native API.
        /// </summary>
        public int                          AtRate;

        #endregion
    }
}
