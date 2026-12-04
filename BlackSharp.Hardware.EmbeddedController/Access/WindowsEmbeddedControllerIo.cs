// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Interop.Windows.Utilities;
using Microsoft.Win32.SafeHandles;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Routes vendor EC operations through the OS file-handle and I/O control APIs.
    /// </summary>
    internal sealed class WindowsEmbeddedControllerIo : IWindowsEmbeddedControllerIo
    {
        #region Properties

        /// <summary>
        /// Gets the shared stateless Windows device access.
        /// </summary>
        internal static WindowsEmbeddedControllerIo Instance { get; } = new();

        /// <inheritdoc/>
        public bool IsSupported => PlatformOperatingSystem.IsWindows();

        #endregion

        #region Public

        /// <inheritdoc/>
        public SafeFileHandle Open(string path, DesiredAccess access, FileShareMode shareMode)
        {
            return SafeFileHandler.OpenSafeFileHandle(path, access, shareMode, IntPtr.Zero, FileCreationDisposition.OpenExisting, 0, IntPtr.Zero);
        }

        /// <inheritdoc/>
        public bool TryExchange<TCommand>(SafeFileHandle handle, uint code, TCommand input, out TCommand output, out uint bytesReturned)
            where TCommand : unmanaged
        {
            return Kernel32.DeviceIoControl(handle, code, input, out output, out bytesReturned, out _);
        }

        #endregion
    }
}
