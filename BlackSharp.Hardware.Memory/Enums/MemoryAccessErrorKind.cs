// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Enums
{
    /// <summary>
    /// Describes a transport-independent memory access failure.
    /// </summary>
    public enum MemoryAccessErrorKind
    {
        /// <summary>
        /// No error occurred.
        /// </summary>
        None = 0,

        /// <summary>
        /// The requested device did not acknowledge or does not exist.
        /// </summary>
        DeviceMissing = 1,

        /// <summary>
        /// The resource is currently busy.
        /// </summary>
        Busy = 2,

        /// <summary>
        /// The operation timed out.
        /// </summary>
        Timeout = 3,

        /// <summary>
        /// The caller lacks permission for the operation.
        /// </summary>
        PermissionDenied = 4,

        /// <summary>
        /// The backend does not implement the requested operation.
        /// </summary>
        Unsupported = 5,

        /// <summary>
        /// The request is invalid for the selected transport.
        /// </summary>
        InvalidRequest = 6,

        /// <summary>
        /// The transport failed for another reason.
        /// </summary>
        TransportFailure = 7,
    }
}
