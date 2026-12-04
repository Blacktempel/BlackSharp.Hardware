// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Battery.Interop.Structures
{
    /// <summary>
    /// Represents battery status data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct BatteryStatus
    {
        #region Fields

        /// <summary>
        /// Carries the power state value exchanged with the native API.
        /// </summary>
        public uint PowerState;

        /// <summary>
        /// Carries the capacity value exchanged with the native API.
        /// </summary>
        public uint Capacity;

        /// <summary>
        /// Carries the voltage value exchanged with the native API.
        /// </summary>
        public uint Voltage;

        /// <summary>
        /// Carries the rate value exchanged with the native API.
        /// </summary>
        public int  Rate;

        #endregion
    }
}
