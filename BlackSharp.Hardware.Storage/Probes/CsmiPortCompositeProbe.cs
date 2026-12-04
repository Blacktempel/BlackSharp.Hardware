// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers csmi port composite entries exposed by the system.
    /// </summary>
    public static class CsmiPortCompositeProbe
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
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            bool changed = false;

            // CSMI discovery is layered: driver information describes the controller, topology identifies a physical
            // member, and ATA pass-through supplies the member's identity and health data.
            if (CsmiProbe.TryPopulateDriverInfoFromHandle(device, ioControl, handle))
            {
                changed = true;
            }

            if (CsmiProbe.TryPopulateTopologyDataFromHandle(device, ioControl, handle))
            {
                changed = true;
            }

            if (CsmiProbe.TryPopulateAtaDataFromHandle(device, ioControl, handle))
            {
                changed = true;
            }

            if (changed && !string.IsNullOrWhiteSpace(scsiPortPath))
            {
                // Keep the port path only after CSMI returned usable data so later refreshes do not prefer an unproven
                // alternate route.
                device.AlternateDevicePath = scsiPortPath;
            }

            return changed;
        }

        #endregion
    }
}
