// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers raid SCSI port entries exposed by the system.
    /// </summary>
    public static class RaidScsiPortProbe
    {
        #region Public

        /// <summary>
        /// Attempts to populate data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateData(StorageDevice device, IStorageIoControl ioControl)
        {
            return StorageProbeDeviceAccess.TryPopulateScsiPort(device, ioControl, TryPopulateDataFromHandle);
        }

        /// <summary>
        /// Attempts to populate data from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="scsiPortPath">The SCSI port path used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDataFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle, string scsiPortPath)
        {
            // SCSI inquiry and capacity are independent probes. Preserve data from either one and
            // record the port path whenever that probe supplied useful metadata.
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            bool changed = false;

            if (ScsiInquiryProbe.TryPopulateDataFromHandle(device, ioControl, handle))
            {
                device.AlternateDevicePath = scsiPortPath;
                changed                    = true;
            }

            if (ScsiCapacityProbe.TryPopulateDataFromHandle(device, ioControl, handle))
            {
                device.AlternateDevicePath = scsiPortPath;
                changed                    = true;
            }

            if (changed && string.IsNullOrWhiteSpace(device.Controller.Kind))
            {
                device.Controller.Kind = StorageTextConstants.RaidScsi;
            }

            return changed;
        }

        #endregion
    }
}
