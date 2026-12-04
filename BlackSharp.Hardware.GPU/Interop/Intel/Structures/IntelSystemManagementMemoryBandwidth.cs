// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management memory bandwidth data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementMemoryBandwidth
    {
        #region Fields

        /// <summary>
        /// Carries the read counter value exchanged with the native API.
        /// </summary>
        public ulong ReadCounter;

        /// <summary>
        /// Carries the write counter value exchanged with the native API.
        /// </summary>
        public ulong WriteCounter;

        /// <summary>
        /// Carries the max bandwidth value exchanged with the native API.
        /// </summary>
        public ulong MaxBandwidth;

        /// <summary>
        /// Carries the timestamp value exchanged with the native API.
        /// </summary>
        public ulong Timestamp;

        #endregion
    }
}
