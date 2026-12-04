// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management power energy counter data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementPowerEnergyCounter
    {
        #region Fields

        /// <summary>
        /// Carries the energy value exchanged with the native API.
        /// </summary>
        public ulong Energy;

        /// <summary>
        /// Carries the timestamp value exchanged with the native API.
        /// </summary>
        public ulong Timestamp;

        #endregion
    }
}
