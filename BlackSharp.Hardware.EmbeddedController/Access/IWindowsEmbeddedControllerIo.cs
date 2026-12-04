// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Opens vendor EC devices and exchanges fixed-layout command records.
    /// </summary>
    internal interface IWindowsEmbeddedControllerIo
    {
        #region Properties

        /// <summary>
        /// Gets whether this source supports Windows device queries.
        /// </summary>
        bool IsSupported { get; }

        #endregion

        #region Public

        /// <summary>
        /// Opens the existing vendor device with the specified access and sharing mode.
        /// </summary>
        /// <param name="path">The vendor device path.</param>
        /// <param name="access">The required device access.</param>
        /// <param name="shareMode">The permitted sharing mode.</param>
        /// <returns>The handle owned by the caller.</returns>
        SafeFileHandle Open(string path, DesiredAccess access, FileShareMode shareMode);

        /// <summary>
        /// Sends one command buffer with the vendor device's I/O control code.
        /// </summary>
        /// <typeparam name="TCommand">The fixed layout of the input and output record.</typeparam>
        /// <param name="handle">The open device handle.</param>
        /// <param name="code">The vendor operation code.</param>
        /// <param name="input">The encoded request.</param>
        /// <param name="output">Receives the command result.</param>
        /// <param name="bytesReturned">Receives the number of result bytes.</param>
        /// <returns>Whether the device acknowledged the transaction.</returns>
        bool TryExchange<TCommand>(SafeFileHandle handle, uint code, TCommand input, out TCommand output, out uint bytesReturned)
            where TCommand : unmanaged;

        #endregion
    }
}
