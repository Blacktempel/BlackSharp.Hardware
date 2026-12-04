// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the storage probe device access implementation used by the hardware monitoring system.
    /// </summary>
    static class StorageProbeDeviceAccess
    {
        #region Public

        /// <summary>
        /// Attempts to populate device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="populateData">The populate data used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDevice(
            StorageDevice device,
            IStorageIoControl ioControl,
            Func<StorageDevice, IStorageIoControl, SafeFileHandle, bool> populateData)
        {
            return TryPopulateDevice(
                device,
                ioControl,
                populateData,
                (targetDevice, targetIoControl, handle, callback) =>
                    callback(targetDevice, targetIoControl, handle));
        }

        /// <summary>
        /// Attempts to populate device.
        /// </summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <param name="populateData">The populate data used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDevice<TState>(
            StorageDevice device,
            IStorageIoControl ioControl,
            TState state,
            Func<StorageDevice, IStorageIoControl, SafeFileHandle, TState, bool> populateData)
        {
            if (device == null
             || ioControl == null
             || populateData == null
             || string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            // Centralize handle creation and disposal so individual protocol probes cannot accidentally retain a stale
            // device handle across hotplug or refresh cycles.
            var handle = OpenDevice(ioControl, device.DevicePath);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                return populateData(device, ioControl, handle, state);
            }
        }

        /// <summary>
        /// Attempts to populate SCSI port.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="populateData">The populate data used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateScsiPort(
            StorageDevice device,
            IStorageIoControl ioControl,
            Func<StorageDevice, IStorageIoControl, SafeFileHandle, string, bool> populateData)
        {
            if (device == null
             || ioControl == null
             || populateData == null
             || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

            var scsiPortPath = StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value);

            // Port-oriented miniport commands must target \\.\ScsiN rather than the disk interface path used by ordinary
            // storage property and pass-through requests.
            var handle       = OpenDevice(ioControl, scsiPortPath);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                return populateData(device, ioControl, handle, scsiPortPath);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Opens device.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>The value produced by open device.</returns>
        private static SafeFileHandle OpenDevice(IStorageIoControl ioControl, string devicePath)
        {
            return ioControl.OpenDevice(
                devicePath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);
        }

        #endregion
    }
}
