// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Utilities
{
    /// <summary>
    /// Provides reusable operations for storage power state.
    /// </summary>
    internal static class StoragePowerStateHelper
    {
        #region Public

        /// <summary>
        /// Attempts to get device power state.
        /// </summary>
        /// <param name="path">The Windows device path. A blank path is not queried.</param>
        /// <param name="isPoweredOn">Receives the current power state on success.</param>
        /// <returns>Whether Windows reported the device power state.</returns>
        public static bool TryGetDevicePowerState(string path, out bool isPoweredOn)
        {
            isPoweredOn = false;

            if (string.IsNullOrWhiteSpace(path) || !OS.IsWindows())
            {
                return false;
            }

            //Open device for query operations only,
            //as opening for smart read/write operations can already spin up the disk.
            using var handle = Kernel32.CreateFileS(
                path,
                DesiredAccess.None,
                FileShareMode.Read,
                IntPtr.Zero,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.None,
                IntPtr.Zero);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            return Kernel32.GetDevicePowerState(handle, out isPoweredOn);
        }

        #endregion
    }
}
