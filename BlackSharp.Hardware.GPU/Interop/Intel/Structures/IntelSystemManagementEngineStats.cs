// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management engine stats data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementEngineStats
    {
        #region Fields

        /// <summary>
        /// Carries the active time value exchanged with the native API.
        /// </summary>
        public ulong ActiveTime;

        /// <summary>
        /// Carries the timestamp value exchanged with the native API.
        /// </summary>
        public ulong Timestamp;

        #endregion
    }
}
