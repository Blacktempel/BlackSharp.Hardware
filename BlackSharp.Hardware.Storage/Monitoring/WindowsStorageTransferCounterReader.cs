// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Utilities;
using System.Globalization;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Reads cumulative transfer counters from a Windows disk interface.
    /// </summary>
    internal sealed class WindowsStorageTransferCounterReader : IStorageTransferCounterReader
    {
        #region Constructor

        /// <summary>
        /// Initializes the reader with storage I/O access.
        /// </summary>
        /// <param name="ioControl">The Windows storage I/O access.</param>
        /// <exception cref="ArgumentNullException"><paramref name="ioControl"/> is <see langword="null"/>.</exception>
        public WindowsStorageTransferCounterReader(IStorageIoControl ioControl)
        {
            _ioControl = ioControl ?? throw new ArgumentNullException(nameof(ioControl));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the start of a Win32 plug-and-play interface path.
        /// </summary>
        private const string DeviceInterfacePrefix = @"\\?\";

        /// <summary>
        /// Identifies the DOS device path prefix for a physical disk.
        /// </summary>
        private const string PhysicalDrivePrefix = @"\\.\PhysicalDrive";

        /// <summary>
        /// Identifies the disk interface class at the end of a plug-and-play interface path.
        /// </summary>
        private static readonly string DiskInterfaceSuffix = "#" + DeviceInterfaceGuids.Disk.ToString("B");

        /// <summary>
        /// Stores the provider used to open disks and query their performance counters.
        /// </summary>
        private readonly IStorageIoControl _ioControl;

        /// <summary>
        /// Stores the native disk performance response for the current sample.
        /// </summary>
        private readonly byte[] _response = new byte[Marshal.SizeOf<DISK_PERFORMANCE>()];

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryRead(StorageDevice device, out StorageTransferCounters counters)
        {
            counters = default;

            if (StorageDeviceFilter.IsExcluded(device))
            {
                return false;
            }

            var path = device?.DevicePath;

            // RAID members may only have a SCSI port path. A disk path identifies a single OS disk.
            if (!TryIdentifyDiskPath(path, out var physicalDriveNumber))
            {
                path = device?.AlternateDevicePath;

                if (!TryIdentifyDiskPath(path, out physicalDriveNumber))
                {
                    return false;
                }
            }

            var expectedNumber = device.StorageDeviceNumber ?? physicalDriveNumber;

            if (physicalDriveNumber.HasValue && physicalDriveNumber != expectedNumber)
            {
                return false;
            }

            using var handle = _ioControl.OpenDevice(
                path,
                DesiredAccess.None,
                FileShareMode.All,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid || handle.IsClosed)
            {
                return false;
            }

            Array.Clear(_response, 0, _response.Length);

            // Query the shared disk counters. Disabling collection would affect other consumers of the same counters.
            if (!_ioControl.SendRawIoControl(handle, IoControlCodes.IOCTL_DISK_PERFORMANCE, null, _response, out var bytesReturned)
             || bytesReturned != _response.Length)
            {
                return false;
            }

            var response = MemoryMarshal.Read<DISK_PERFORMANCE>(_response);

            if (response.BytesRead < 0 || response.BytesWritten < 0
             || (expectedNumber.HasValue && response.StorageDeviceNumber != expectedNumber.Value))
            {
                return false;
            }

            counters = new StorageTransferCounters((ulong)response.BytesRead, (ulong)response.BytesWritten);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Recognizes a physical drive path or a disk interface path.
        /// </summary>
        /// <param name="path">The path to examine. A null or empty path is rejected.</param>
        /// <param name="number">Receives the number embedded in a physical drive path, or <see langword="null"/> for a disk interface.</param>
        /// <returns><see langword="true"/> if the path identifies a disk; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyDiskPath(string path, out uint? number)
        {
            number = null;

            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            if (path.StartsWith(PhysicalDrivePrefix, StringComparison.OrdinalIgnoreCase)
             && uint.TryParse(path.Substring(PhysicalDrivePrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var physicalDriveNumber))
            {
                number = physicalDriveNumber;

                return true;
            }

            return path.StartsWith(DeviceInterfacePrefix, StringComparison.Ordinal)
                && path.EndsWith(DiskInterfaceSuffix, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
