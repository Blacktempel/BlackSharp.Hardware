// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Represents a transport-independent failure while retaining the backend's diagnostic code.
    /// </summary>
    public readonly struct MemoryAccessError
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryAccessError"/> structure.
        /// </summary>
        /// <param name="kind">The normalized failure category.</param>
        /// <param name="nativeCode">The backend-specific diagnostic code, when available.</param>
        /// <param name="ioctlFailure">The complete driver I/O control failure, when the transport supplied one.</param>
        public MemoryAccessError(MemoryAccessErrorKind kind, int nativeCode = 0, DriverIoctlFailure? ioctlFailure = null)
        {
            Kind         = kind;
            NativeCode   = nativeCode;
            IoctlFailure = ioctlFailure;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the normalized failure category.
        /// </summary>
        public MemoryAccessErrorKind Kind { get; }

        /// <summary>
        /// Gets the backend-specific diagnostic code, when available.
        /// </summary>
        public int NativeCode { get; }

        /// <summary>
        /// Gets the complete driver I/O control failure, when available.
        /// </summary>
        public DriverIoctlFailure? IoctlFailure { get; }

        /// <summary>
        /// Gets the value representing success.
        /// </summary>
        public static MemoryAccessError None => default;

        #endregion
    }
}
