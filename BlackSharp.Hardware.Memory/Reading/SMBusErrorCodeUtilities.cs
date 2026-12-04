// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Provides reusable operations for normalized SMBus failures.
    /// </summary>
    internal static class SMBusErrorCodeUtilities
    {
        #region Public

        /// <summary>
        /// Determines whether a device definitively did not acknowledge.
        /// </summary>
        /// <param name="error">The normalized error information used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested device is missing; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsDeviceMissing(MemoryAccessError error)
        {
            return error.Kind == MemoryAccessErrorKind.DeviceMissing;
        }

        #endregion
    }
}
