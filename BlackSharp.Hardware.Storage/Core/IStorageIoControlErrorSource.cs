// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Exposes the native result of the most recent I/O control call.
    /// </summary>
    internal interface IStorageIoControlErrorSource
    {
        #region Properties

        /// <summary>
        /// Gets the native error code of the most recent I/O control call, or zero on success.
        /// </summary>
        int LastIoControlError { get; }

        #endregion
    }
}
