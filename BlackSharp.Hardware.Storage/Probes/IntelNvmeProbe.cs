// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Reads disks managed by the Intel NVMe driver.
    /// </summary>
    public static class IntelNvmeProbe
    {
        #region Public

        /// <summary>
        /// Reads identity and SMART data through the Intel NVMe miniport.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateIntelNvmeData(StorageDevice device, IStorageIoControl ioControl)
        {
            if (ioControl == null || !HasIntelAdapterAddress(device))
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);
            var handle = OpenAdapter(device, ioControl);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                var signature = IntelNvmeConstants.CreateIntelSignature();

                var identifyOk  = IntelNvmeMiniport.TryIdentifyController(ioControl, handle, signature, device, out var identifyData );
                var namespaceOk = IntelNvmeMiniport.TryIdentifyNamespace (ioControl, handle, signature, device, out var namespaceData);
                var smartOk     = IntelNvmeMiniport.TryReadSmartLog      (ioControl, handle, signature, device, out var smartLogData );

                if (identifyOk)
                {
                    device.Nvme.IntelIdentifyControllerData = identifyData;
                    device.Nvme.IdentifyControllerData      = identifyData;

                    IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(device, identifyData);

                    device.BusType       = StorageBusType.Nvme;
                    device.TransportKind = StorageTransportKind.Nvme;

                    if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                    {
                        device.Controller.Kind = ControllerKindNames.NvmePci;
                    }
                }

                if (namespaceOk)
                {
                    device.Nvme.IdentifyNamespaceData = namespaceData;

                    NvmeNamespaceParser.ApplyNamespaceData(device, namespaceData);

                    device.BusType       = StorageBusType.Nvme;
                    device.TransportKind = StorageTransportKind.Nvme;
                }

                if (smartOk)
                {
                    device.Nvme.IntelSmartLogData = smartLogData;
                    device.Nvme.SmartLogData      = smartLogData;

                    NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                    device.SupportsSmart = true;
                    device.BusType       = StorageBusType.Nvme;
                    device.TransportKind = StorageTransportKind.Nvme;
                }

                return identifyOk || namespaceOk || smartOk;
            }
        }

        /// <summary>
        /// Refreshes the Intel NVMe SMART log through the SCSI adapter.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryRefreshIntelNvmeSmartLog(StorageDevice device, IStorageIoControl ioControl)
        {
            if (ioControl == null || !HasIntelAdapterAddress(device))
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);
            var handle = OpenAdapter(device, ioControl);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                if (!IntelNvmeMiniport.TryReadSmartLog(ioControl, handle, IntelNvmeConstants.CreateIntelSignature(), device, out var smartLogData))
                {
                    return false;
                }

                // Store the vendor log in both NVMe snapshots.
                device.Nvme.IntelSmartLogData = smartLogData;
                device.Nvme.SmartLogData      = smartLogData;

                NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                device.SupportsSmart = true;
                device.BusType       = StorageBusType.Nvme;
                device.TransportKind = StorageTransportKind.Nvme;

                return true;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks the legacy Intel NVMe service and the SCSI address.
        /// </summary>
        /// <param name="device">The disk to check. A <see langword="null"/> value has no address.</param>
        /// <returns><see langword="true"/> if the disk has a recognized service and a complete SCSI address.</returns>
        private static bool HasIntelAdapterAddress(StorageDevice device)
        {
            return device != null
                && string.Equals(device.Controller.Service?.Trim(), ControllerServiceNames.IaNvme, StringComparison.OrdinalIgnoreCase)
                && device.Scsi.PortNumber.HasValue
                && device.Scsi.PathID.HasValue
                && device.Scsi.TargetID.HasValue
                && device.Scsi.Lun.HasValue;
        }

        /// <summary>
        /// Opens the SCSI adapter for Intel NVMe commands.
        /// </summary>
        /// <param name="device">The disk with a SCSI port number.</param>
        /// <param name="ioControl">The storage I/O backend.</param>
        /// <returns>The adapter handle supplied by the backend. A stopped scope returns <see langword="null"/>.</returns>
        private static SafeFileHandle OpenAdapter(StorageDevice device, IStorageIoControl ioControl)
        {
            if (StorageProbeIoScope.ShouldStop(ioControl))
            {
                return null;
            }

            return ioControl.OpenDevice(
                StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value),
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);
        }

        #endregion
    }
}
