// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers raid controller port entries exposed by the system.
    /// </summary>
    public static class RaidControllerPortProbe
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

            // First enrich the controller identity, then use the port path for RAID-specific member discovery.
            if (ioControl.TryGetStorageAdapterDescriptor(handle, out var adapterDescriptor))
            {
                if (device.BusType == StorageBusType.Unknown && adapterDescriptor.BusType != StorageBusType.Unknown)
                {
                    device.BusType = adapterDescriptor.BusType;
                    changed        = true;
                }

                if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                {
                    device.Controller.Kind = ControllerKindNames.RaidPort;
                    changed                = true;
                }
            }

            if (ioControl.TryGetStorageDeviceDescriptor(handle, out var deviceDescriptor))
            {
                if (string.IsNullOrWhiteSpace(device.VendorName) && !string.IsNullOrWhiteSpace(deviceDescriptor.VendorID))
                {
                    device.VendorName = deviceDescriptor.VendorID;
                    changed           = true;
                }

                if (string.IsNullOrWhiteSpace(device.ProductName) && !string.IsNullOrWhiteSpace(deviceDescriptor.ProductID))
                {
                    device.ProductName = deviceDescriptor.ProductID;
                    changed            = true;
                }

                if (string.IsNullOrWhiteSpace(device.ProductRevision) && !string.IsNullOrWhiteSpace(deviceDescriptor.ProductRevision))
                {
                    device.ProductRevision = deviceDescriptor.ProductRevision;
                    changed                = true;
                }

                if (string.IsNullOrWhiteSpace(device.SerialNumber) && !string.IsNullOrWhiteSpace(deviceDescriptor.SerialNumber))
                {
                    device.SerialNumber = deviceDescriptor.SerialNumber;
                    changed             = true;
                }
            }

            if (ioControl.TryGetScsiAddress(handle, out var scsiAddress))
            {
                device.Scsi.PathID   = scsiAddress.PathID;
                device.Scsi.TargetID = scsiAddress.TargetID;
                device.Scsi.Lun      = scsiAddress.Lun;
                changed              = true;
            }

            if (ioControl.TryGetSmartVersion(handle, out var smartVersionInfo))
            {
                device.SupportsSmart   = true;
                device.SmartVersionRaw = smartVersionInfo.Capabilities;
                changed                = true;
            }

            if (changed)
            {
                device.AlternateDevicePath = scsiPortPath;
            }

            return changed;
        }

        #endregion
    }
}
