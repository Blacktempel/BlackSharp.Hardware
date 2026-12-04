// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Creates storage I/O control instances from the available platform data.
    /// </summary>
    internal static class StorageIoControlFactory
    {
        #region Public

        /// <summary>
        /// Creates the storage I/O access for the current operating system.
        /// </summary>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>The platform storage I/O access.</returns>
        /// <exception cref="PlatformNotSupportedException">The platform is neither Windows nor Linux.</exception>
        public static IStorageIoControl Create(DriverDevice driver = null)
        {
            if (OS.IsWindows())
            {
                return new WindowsStorageIoControl(driver);
            }

            if (OS.IsLinux())
            {
                return new LinuxStorageIoControl();
            }

            throw new PlatformNotSupportedException("Storage IOCTL access is currently implemented for Windows and Linux only.");
        }

        #endregion
    }
}
