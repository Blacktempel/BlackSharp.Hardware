// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;
using Microsoft.Win32.SafeHandles;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Runs disk discovery, device I/O plus topology notifications.
    /// </summary>
    internal sealed class SystemStoragePlatform : IStoragePlatform
    {
        #region Constructor

        /// <summary>
        /// Creates the stateless platform adapter.
        /// </summary>
        private SystemStoragePlatform()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the process-wide adapter for the local operating system.
        /// </summary>
        internal static readonly SystemStoragePlatform Instance = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public List<StorageDevice> EnumerateRawDisks(bool excludeUsbDevices)
        {
            return EnumerateRawDisks(excludeUsbDevices, null);
        }

        /// <summary>
        /// Enumerates disks with the supplied Windows kernel SMART fallback.
        /// </summary>
        /// <param name="excludeUsbDevices">Whether to omit USB disks.</param>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>The detected disks with their current partitions.</returns>
        internal List<StorageDevice> EnumerateRawDisks(bool excludeUsbDevices, DriverDevice driver)
        {
            var engine        = new StorageDetectionEngine(StorageIoControlFactory.Create(driver));
            var disks         = engine.GetDisks(excludeUsbDevices);
            var ioControl     = CreateIoControl();
            var volumeExtents = new WindowsVolumeExtentMap(ioControl);

            if (ioControl is WindowsStorageIoControl windowsIo)
            {
                // Associate each detected disk's alternate paths with its device identity.
                foreach (var disk in disks)
                {
                    windowsIo.RegisterDeviceAliases(disk);
                }
            }

            // Read each disk's partitions using the volume lookup shared by this scan.
            foreach (var disk in disks)
            {
                StoragePartitionReader.PopulatePartitions(disk, ioControl, volumeExtents, !excludeUsbDevices);

                disk.LastUpdatedUtc = DateTime.UtcNow;
            }

            return disks;
        }

        /// <inheritdoc/>
        public IStorageIoControl CreateIoControl()
        {
            return StorageIoControlFactory.Create();
        }

        /// <inheritdoc/>
        public IStorageTransferCounterReader CreateTransferCounterReader()
        {
            if (OS.IsWindows())
            {
                return new WindowsStorageTransferCounterReader(CreateIoControl());
            }

            if (OS.IsLinux())
            {
                return new LinuxStorageTransferCounterReader();
            }

            return null;
        }

        /// <inheritdoc/>
        public bool IsMediaWatchCandidate(StorageDevice device)
        {
            return StorageMediaPresenceMonitor.IsMediaWatchCandidate(device);
        }

        /// <inheritdoc/>
        public bool? GetMediaPresentState(StorageDevice device)
        {
            return StorageMediaPresenceMonitor.GetMediaPresentState(device);
        }

        /// <inheritdoc/>
        public bool ShouldHideNoMediaDevice(StorageDevice device)
        {
            return OS.IsLinux() && StorageMediaPresenceMonitor.ShouldHideLinuxNoMediaDevice(device);
        }

        /// <inheritdoc/>
        public void WakeUp(StorageDevice device)
        {
            var ioControl = CreateIoControl();

            SafeFileHandle handle;

            if (OS.IsWindows() && ioControl is WindowsStorageIoControl windowsIo)
            {
                handle = windowsIo.OpenDeviceSynchronous(
                    device.DevicePath,
                    DesiredAccess.GenericRead,
                    FileShareMode.ReadWrite,
                    FileCreationDisposition.OpenExisting,
                    FileFlagsAndAttributes.Normal);
            }
            else
            {
                handle = ioControl.OpenDevice(
                    device.DevicePath,
                    DesiredAccess.GenericRead,
                    FileShareMode.ReadWrite,
                    FileCreationDisposition.OpenExisting,
                    FileFlagsAndAttributes.Normal);
            }

            using (handle)
            {
                var buffer = new byte[512];

                if (OS.IsWindows())
                {
                    Kernel32.SetFilePointerEx(handle, 0, IntPtr.Zero, 0);

                    Kernel32.ReadFile(handle, buffer, (uint)buffer.Length, out _, IntPtr.Zero);
                }
                else
                {
                    using (var stream = new FileStream(handle, FileAccess.Read))
                    {
#pragma warning disable CA2022
                        // A partial read is sufficient to wake the device.
                        stream.Read(buffer, 0, buffer.Length);
#pragma warning restore CA2022
                    }
                }
            }
        }

        /// <inheritdoc/>
        public void WatchDeviceChanges(WaitHandle stopSignal, AutoResetEvent rescanSignal)
        {
            if (OS.IsWindows())
            {
                WindowsStorageDeviceChangeMonitor.Run(stopSignal, rescanSignal);
            }
            else if (OS.IsLinux())
            {
                LinuxStorageDeviceChangeMonitor.Run(stopSignal, rescanSignal);
            }
        }

        /// <inheritdoc/>
        public void WakeDeviceChangeMonitor()
        {
            if (OS.IsWindows())
            {
                WindowsStorageDeviceChangeMonitor.RequestStop();
            }
        }

        /// <inheritdoc/>
        public void ClearDeviceOpenCooldowns(IEnumerable<StorageDevice> devices)
        {
            if (OS.IsWindows())
            {
                WindowsStorageIoControl.ClearTimeoutCooldownForTopologyChange(devices);
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Wakes the storage scan when the change signal remains active.
        /// </summary>
        /// <param name="signal">The storage runtime's rescan signal.</param>
        internal static void SignalStorageChange(AutoResetEvent signal)
        {
            try
            {
                signal?.Set();
            }
            catch
            {
                // Do not surface failures from the event handle through the native notification callback.
            }
        }

        #endregion
    }
}
