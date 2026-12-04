// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers raid port composite entries exposed by the system.
    /// </summary>
    public static class RaidPortCompositeProbe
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

            // RAID drivers expose overlapping capabilities through several miniport contracts. Run every compatible
            // probe against the already opened port so later probes can enrich identity, capacity, and SMART data.
            if (RaidControllerPortProbe.TryPopulateDataFromHandle(device, ioControl, handle, scsiPortPath))
            {
                changed = true;
            }

            if (RaidScsiPortProbe.TryPopulateDataFromHandle(device, ioControl, handle, scsiPortPath))
            {
                changed = true;
            }

            if (RaidSatPortProbe.TryPopulateDataFromHandle(device, ioControl, handle, scsiPortPath))
            {
                changed = true;
            }

            if (ScsiMiniportPortProbe.TryPopulateDataFromHandle(device, ioControl, handle, scsiPortPath))
            {
                changed = true;
            }

            if (changed && string.IsNullOrWhiteSpace(device.Controller.Kind))
            {
                // A more specific child probe may already have named the controller; use the composite label only as a
                // fallback when the port yielded data without identifying its protocol family.
                device.Controller.Kind = ControllerKindNames.RaidPort;
            }

            return changed;
        }

        #endregion
    }
}
