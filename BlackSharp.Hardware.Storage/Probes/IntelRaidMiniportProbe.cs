// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers Intel raid miniport entries exposed by the system.
    /// </summary>
    public static class IntelRaidMiniportProbe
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
            if (device == null || ioControl == null || !device.Scsi.PortNumber.HasValue
             || device.ProbePlan?.IsDeferred(StorageProbeOperation.IntelRaidMiniport) == true)
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);
            var scsiPortPath = StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value);

            var handle = ioControl.OpenDevice(
                scsiPortPath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                return TryPopulateDataFromHandle(device, ioControl, handle, scsiPortPath);
            }
        }

        /// <summary>
        /// Attempts to populate data with signature sweep.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDataWithSignatureSweep(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || !device.Scsi.PortNumber.HasValue
             || device.ProbePlan?.IsDeferred(StorageProbeOperation.IntelRaidMiniportSignatureSweep) == true)
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);
            var scsiPortPath = StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value);

            var handle = ioControl.OpenDevice(
                scsiPortPath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                return TryPopulateDataWithSignatureSweepFromHandle(device, ioControl, handle, scsiPortPath);
            }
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
            if (device == null || ioControl == null || handle == null || handle.IsInvalid
             || device.ProbePlan?.IsDeferred(StorageProbeOperation.IntelRaidMiniport) == true)
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);
            var primarySignature = GetPrimarySignature(device.Controller.Service);

            return TryPopulateDataWithSignature(device, ioControl, handle, scsiPortPath, primarySignature);
        }

        /// <summary>
        /// Attempts to populate data with signature sweep from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="scsiPortPath">The SCSI port path used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDataWithSignatureSweepFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle, string scsiPortPath)
        {
            if (device == null || ioControl == null || handle == null || handle.IsInvalid
             || device.ProbePlan?.IsDeferred(StorageProbeOperation.IntelRaidMiniportSignatureSweep) == true)
            {
                return false;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);
            var signatures   = GetSignatureAttemptOrder(device.Controller.Service);

            var cachedLog = device.Nvme.IntelSmartLogData;
            bool any = false;

            // Read pages with each signature until identity is complete with a newly read SMART log, or I/O stops.
            for (int i = 0; i < signatures.Count; ++i)
            {
                if (StorageProbeIoScope.ShouldStop(ioControl))
                {
                    break;
                }

                if (TryPopulateDataWithSignature(device, ioControl, handle, scsiPortPath, signatures[i]))
                {
                    any = true;

                    if (device.Nvme.IntelIdentifyControllerData?.Length > 0
                     && device.Nvme.IdentifyNamespaceData?.Length > 0
                     && device.Nvme.IntelSmartLogData?.Length > 0
                     && !ReferenceEquals(cachedLog, device.Nvme.IntelSmartLogData))
                    {
                        break;
                    }
                }
            }

            return any;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to populate data with signature.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="scsiPortPath">The SCSI port path used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryPopulateDataWithSignature(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle, string scsiPortPath, byte[] signature)
        {
            var identifyOk  = IntelNvmeMiniport.TryIdentifyController(ioControl, handle, signature, device, out var identifyData );
            var namespaceOk = IntelNvmeMiniport.TryIdentifyNamespace (ioControl, handle, signature, device, out var namespaceData);
            var smartOk     = IntelNvmeMiniport.TryReadSmartLog      (ioControl, handle, signature, device, out var smartLogData );

            if (identifyOk)
            {
                device.Nvme.IntelIdentifyControllerData = identifyData;
                device.Nvme.IdentifyControllerData      = identifyData;

                IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(device, identifyData);

                device.BusType             = StorageBusType.Nvme;
                device.AlternateDevicePath = scsiPortPath;
            }

            if (namespaceOk)
            {
                device.Nvme.IdentifyNamespaceData = namespaceData;

                NvmeNamespaceParser.ApplyNamespaceData(device, namespaceData);

                device.BusType             = StorageBusType.Nvme;
                device.AlternateDevicePath = scsiPortPath;
            }

            if (smartOk)
            {
                device.Nvme.IntelSmartLogData = smartLogData;
                device.Nvme.SmartLogData      = smartLogData;

                NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                device.SupportsSmart       = true;
                device.BusType             = StorageBusType.Nvme;
                device.AlternateDevicePath = scsiPortPath;
            }

            if (identifyOk || namespaceOk || smartOk)
            {
                device.Controller.Class = string.IsNullOrWhiteSpace(device.Controller.Class) ? "SCSIAdapter" : device.Controller.Class;

                if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                {
                    device.Controller.Kind = device.Controller.Family == StorageControllerFamily.IntelVroc ? "NVMe RAID" : "RAID";
                }
            }

            return identifyOk || namespaceOk || smartOk;
        }

        /// <summary>
        /// Retrieves primary signature.
        /// </summary>
        /// <param name="controllerService">The controller service used by the operation.</param>
        /// <returns>The requested primary signature entries.</returns>
        private static byte[] GetPrimarySignature(string controllerService)
        {
            if (string.Equals(controllerService, ControllerServiceNames.IaVroc, StringComparison.OrdinalIgnoreCase))
            {
                return IntelRaidMiniportConstants.CreateNvmeRaidSignature();
            }

            if (!string.IsNullOrWhiteSpace(controllerService) && controllerService.StartsWith(ControllerServiceNames.IaStorPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return IntelRaidMiniportConstants.CreateIntelMiniSignature();
            }

            return IntelRaidMiniportConstants.CreateNvmeMiniSignature();
        }

        /// <summary>
        /// Retrieves signature attempt order.
        /// </summary>
        /// <param name="controllerService">The controller service used by the operation.</param>
        /// <returns>The requested signature attempt order entries.</returns>
        private static List<byte[]> GetSignatureAttemptOrder(string controllerService)
        {
            var order = new List<byte[]>();

            AddSignature(order, GetPrimarySignature(controllerService)               );
            AddSignature(order, IntelRaidMiniportConstants.CreateIntelMiniSignature());
            AddSignature(order, IntelRaidMiniportConstants.CreateNvmeMiniSignature() );
            AddSignature(order, IntelRaidMiniportConstants.CreateNvmeRaidSignature() );

            return order;
        }

        /// <summary>
        /// Adds signature.
        /// </summary>
        /// <param name="list">The list used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        private static void AddSignature(List<byte[]> list, byte[] signature)
        {
            if (signature == null)
            {
                return;
            }

            // Compare the new signature with each stored candidate.
            for (int i = 0; i < list.Count; ++i)
            {
                if (SignaturesEqual(list[i], signature))
                {
                    return;
                }
            }

            list.Add(signature);
        }

        /// <summary>
        /// Processes signatures equal for the Intel raid miniport component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SignaturesEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }

            // Compare the signatures byte by byte.
            for (int i = 0; i < left.Length; ++i)
            {
                if (left[i] != right[i])
                {
                    return false;
                }
            }

            return true;
        }

        #endregion
    }
}
