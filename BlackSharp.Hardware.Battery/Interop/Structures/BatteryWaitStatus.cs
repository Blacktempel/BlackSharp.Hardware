// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Battery.Interop.Structures
{
    /// <summary>
    /// Represents battery wait status data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct BatteryWaitStatus
    {
        #region Fields

        /// <summary>
        /// Carries the battery tag value exchanged with the native API.
        /// </summary>
        public uint BatteryTag;

        /// <summary>
        /// Defines the maximum duration allowed for timeout.
        /// </summary>
        public uint Timeout;

        /// <summary>
        /// Carries the power state value exchanged with the native API.
        /// </summary>
        public uint PowerState;

        /// <summary>
        /// Carries the low capacity value exchanged with the native API.
        /// </summary>
        public uint LowCapacity;

        /// <summary>
        /// Carries the high capacity value exchanged with the native API.
        /// </summary>
        public uint HighCapacity;

        #endregion
    }
}
