// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Exchanges a fan index and its driver-reported RPM value.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NvidiaManagementLibraryFanSpeedInfo
    {
        #region Fields

        /// <summary>
        /// Selects version one of the twelve-byte native structure.
        /// </summary>
        public const uint Version1 = (1u << 24) | 12u;

        /// <summary>
        /// Identifies the native structure version and size.
        /// </summary>
        public uint Version;

        /// <summary>
        /// Identifies the zero-based fan channel.
        /// </summary>
        public uint Fan;

        /// <summary>
        /// Receives the intended operating speed in revolutions per minute.
        /// </summary>
        public uint Speed;

        #endregion
    }
}
