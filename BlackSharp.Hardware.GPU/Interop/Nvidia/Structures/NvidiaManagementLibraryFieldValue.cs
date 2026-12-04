// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents one NVML field result, including its own status and tagged native value.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NvidiaManagementLibraryFieldValue
    {
        #region Fields

        /// <summary>
        /// Identifies the requested NVML field.
        /// </summary>
        public uint FieldID;

        /// <summary>
        /// Identifies an optional scope within the field.
        /// </summary>
        public uint ScopeID;

        /// <summary>
        /// Contains the sample timestamp in microseconds since the Unix epoch.
        /// </summary>
        public long Timestamp;

        /// <summary>
        /// Contains the query latency in microseconds.
        /// </summary>
        public long LatencyMicroseconds;

        /// <summary>
        /// Identifies the native union member containing the value.
        /// </summary>
        public uint ValueType;

        /// <summary>
        /// Contains the result for this individual field.
        /// </summary>
        public NvidiaManagementLibraryResult Result;

        /// <summary>
        /// Contains the eight-byte native value union.
        /// </summary>
        public ulong Value;

        #endregion
    }
}
