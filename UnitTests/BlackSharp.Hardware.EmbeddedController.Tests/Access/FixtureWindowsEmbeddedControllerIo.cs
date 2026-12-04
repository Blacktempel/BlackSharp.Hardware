// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.EmbeddedController.Access;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Access
{
    /// <summary>
    /// Supplies synthetic vendor EC handles and returns scripted command records.
    /// </summary>
    internal sealed class FixtureWindowsEmbeddedControllerIo : IWindowsEmbeddedControllerIo
    {
        #region Properties

        /// <inheritdoc/>
        public bool IsSupported { get; set; } = true;

        /// <summary>
        /// Gets or sets whether this device can be opened successfully.
        /// </summary>
        internal bool OpenSucceeded { get; set; } = true;

        /// <summary>
        /// Gets or sets whether commands are acknowledged by the simulated device.
        /// </summary>
        internal bool ExchangeSucceeded { get; set; } = true;

        /// <summary>
        /// Gets or sets the simulated device-open exception.
        /// </summary>
        internal Exception OpenError { get; set; }

        /// <summary>
        /// Gets or sets the exception raised during the vendor device exchange.
        /// </summary>
        internal Exception ExchangeError { get; set; }

        /// <summary>
        /// Gets or sets the reported output size, or null for a full command structure.
        /// </summary>
        internal uint? ReturnedBytes { get; set; }

        /// <summary>
        /// Gets or sets the command structure returned by the simulated device.
        /// </summary>
        internal object Reply { get; set; }

        /// <summary>
        /// Gets the number of open calls made by the vendor access layer.
        /// </summary>
        internal int OpenCalls { get; private set; }

        /// <summary>
        /// Gets the number of command exchanges made by the vendor access layer.
        /// </summary>
        internal int Exchanges { get; private set; }

        /// <summary>
        /// Gets the last synthetic handle created for the caller.
        /// </summary>
        internal SafeFileHandle LastHandle { get; private set; }

        /// <summary>
        /// Gets the last vendor path passed to open.
        /// </summary>
        internal string DevicePath { get; private set; }

        /// <summary>
        /// Gets the desired access recorded at open.
        /// </summary>
        internal DesiredAccess DeviceAccess { get; private set; }

        /// <summary>
        /// Gets the sharing mode recorded at open.
        /// </summary>
        internal FileShareMode Sharing { get; private set; }

        /// <summary>
        /// Gets the last I/O control code received by the simulated device.
        /// </summary>
        internal uint DeviceControlCode { get; private set; }

        /// <summary>
        /// Gets the last command input record sent to the simulated device.
        /// </summary>
        internal object Request { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public SafeFileHandle Open(string path, DesiredAccess access, FileShareMode shareMode)
        {
            ++OpenCalls;

            DevicePath   = path;
            DeviceAccess = access;
            Sharing      = shareMode;

            if (OpenError != null)
            {
                throw OpenError;
            }

            LastHandle = new SafeFileHandle(new IntPtr(OpenSucceeded ? 1 : -1), false);

            return LastHandle;
        }

        /// <inheritdoc/>
        public bool TryExchange<TCommand>(SafeFileHandle handle, uint code, TCommand input, out TCommand output, out uint bytesReturned)
            where TCommand : unmanaged
        {
            Assert.AreSame(LastHandle, handle);
            Assert.IsFalse(handle.IsClosed);

            ++Exchanges;

            DeviceControlCode = code;
            Request           = input;

            if (ExchangeError != null)
            {
                throw ExchangeError;
            }

            output        = Reply is TCommand reply ? reply : default;
            bytesReturned = ReturnedBytes ?? (uint)Marshal.SizeOf<TCommand>();

            return ExchangeSucceeded;
        }

        #endregion
    }
}
