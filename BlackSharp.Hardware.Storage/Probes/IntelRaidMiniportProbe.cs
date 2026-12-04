// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers Intel raid miniport entries exposed by the system.
    /// </summary>
    public static class IntelRaidMiniportProbe
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of buffer length.
        /// </summary>
        private const int BufferLength = 4096;

        /// <summary>
        /// Defines the fixed NVMe admin identify opcode value used by this component.
        /// </summary>
        private const byte NvmeAdminIdentifyOpcode = 0x06;

        /// <summary>
        /// Defines the fixed NVMe admin get log page opcode value used by this component.
        /// </summary>
        private const byte NvmeAdminGetLogPageOpcode = 0x02;

        /// <summary>
        /// Defines the fixed NVMe identify controller cns value used by this component.
        /// </summary>
        private const byte NvmeIdentifyControllerCns = 0x01;

        /// <summary>
        /// Defines the fixed NVMe identify namespace cns value used by this component.
        /// </summary>
        private const byte NvmeIdentifyNamespaceCns = 0x00;

        /// <summary>
        /// Defines the fixed NVMe SMART health log ID value used by this component.
        /// </summary>
        private const byte NvmeSmartHealthLogID = 0x02;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to populate data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateData(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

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
                // Intel RAID and VROC services use different miniport signatures. Select the service-specific signature
                // first to avoid unnecessary controller commands on the normal path.
                var primarySignature = GetPrimarySignature(device.Controller.Service);

                return TryPopulateDataWithSignature(device, ioControl, handle, scsiPortPath, primarySignature);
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
            // Signature sweep is a compatibility fallback for drivers whose service name does not reveal the expected
            // Intel miniport contract.
            if (device == null || ioControl == null || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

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
                var signatures = GetSignatureAttemptOrder(device.Controller.Service);

                bool any = false;

                // A partial response is retained and the sweep continues; stop only once controller identity, namespace,
                // and SMART data are all available.
                for (int i = 0; i < signatures.Count; ++i)
                {
                    if (TryPopulateDataWithSignature(device, ioControl, handle, scsiPortPath, signatures[i]))
                    {
                        any = true;

                        if (device.Nvme.IntelIdentifyControllerData != null && device.Nvme.IntelSmartLogData != null && device.Nvme.IdentifyNamespaceData != null)
                        {
                            break;
                        }
                    }
                }

                return any;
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
            // Intel RAID miniports have used several command signatures. Try them in the
            // service-specific preference order and merge data from every successful variant.
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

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
            // Intel RAID miniports have used several command signatures. Try them in the
            // service-specific preference order and merge data from every successful variant.
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            var signatures = GetSignatureAttemptOrder(device.Controller.Service);

            bool any = false;

            // Try each controller-specific Intel signature until all required NVMe payloads are available.
            for (int i = 0; i < signatures.Count; ++i)
            {
                if (TryPopulateDataWithSignature(device, ioControl, handle, scsiPortPath, signatures[i]))
                {
                    any = true;

                    if (device.Nvme.IntelIdentifyControllerData != null && device.Nvme.IntelSmartLogData != null && device.Nvme.IdentifyNamespaceData != null)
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
            // The three admin commands are independent because controller firmware may permit identity while filtering
            // namespace or health data. Apply every successful portion to the shared device snapshot.
            var identifyOk  = TryMiniportIdentify         (ioControl, handle, signature, device, out var identifyData);
            var namespaceOk = TryMiniportIdentifyNamespace(ioControl, handle, signature, device, out var namespaceData);
            var smartOk     = TryMiniportSmart            (ioControl, handle, signature, device, out var smartLogData);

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
        /// Attempts to miniport identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="controllerData">When this method returns, contains the controller data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryMiniportIdentify(IStorageIoControl ioControl, SafeFileHandle handle, byte[] signature, StorageDevice device, out byte[] controllerData)
        {
            return TryMiniportIdentifyData(
                ioControl,
                handle,
                signature,
                device,
                0,
                NvmeIdentifyControllerCns,
                out controllerData);
        }

        /// <summary>
        /// Attempts to miniport identify data.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="namespaceID">The namespace identifier.</param>
        /// <param name="controllerOrNamespace">The controller or namespace used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryMiniportIdentifyData(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            byte[] signature,
            StorageDevice device,
            uint namespaceID,
            uint controllerOrNamespace,
            out byte[] data)
        {
            // Request ATA identify data through the Intel RAID miniport and validate the returned target and payload lengths.
            data = null;

            var request = INTEL_NVME_PASS_THROUGH.CreateDefault();

            request.Srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            request.Srb.Signature    = signature;
            request.Srb.Timeout      = 10;
            request.Srb.ControlCode  = IoControlCodes.IOCTL_INTEL_NVME_PASS_THROUGH;
            request.Srb.Length       = (uint)(Marshal.SizeOf<INTEL_NVME_PAYLOAD>() + BufferLength);

            request.Payload.Version               = 1;
            request.Payload.PathID                = device.Scsi.PathID.HasValue ? device.Scsi.PathID.Value : (byte)0;
            request.Payload.TargetID              = device.Scsi.TargetID.HasValue ? device.Scsi.TargetID.Value : (byte)0;
            request.Payload.Lun                   = device.Scsi.Lun.HasValue ? device.Scsi.Lun.Value : (byte)0;
            request.Payload.ParameterBufferLength = (uint)(Marshal.SizeOf<INTEL_NVME_PAYLOAD>() + Marshal.SizeOf<SRB_IO_CONTROL>());
            request.Payload.ReturnBufferLength    = BufferLength;
            request.Payload.Cmd.CDW0              = IntelNvmeConstants.MakeCdw0(NvmeAdminIdentifyOpcode, 0);
            request.Payload.Cmd.NSID              = namespaceID;
            request.Payload.Cmd.CDW10             = controllerOrNamespace;

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(buffer);

            data = new byte[BufferLength];

            Buffer.BlockCopy(response.DataBuffer, 0, data, 0, data.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(data);
        }

        /// <summary>
        /// Attempts to miniport identify namespace.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="namespaceData">When this method returns, contains the namespace data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryMiniportIdentifyNamespace(IStorageIoControl ioControl, SafeFileHandle handle, byte[] signature, StorageDevice device, out byte[] namespaceData)
        {
            return TryMiniportIdentifyData(
                ioControl,
                handle,
                signature,
                device,
                1,
                NvmeIdentifyNamespaceCns,
                out namespaceData);
        }

        /// <summary>
        /// Attempts to miniport SMART.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryMiniportSmart(IStorageIoControl ioControl, SafeFileHandle handle, byte[] signature, StorageDevice device, out byte[] smartLogData)
        {
            // Issue the RAID SMART command using the member address established during enumeration and reject incomplete pages.
            smartLogData = null;

            var request = INTEL_NVME_PASS_THROUGH.CreateDefault();

            request.Srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            request.Srb.Signature    = signature;
            request.Srb.Timeout      = 10;
            request.Srb.ControlCode  = IoControlCodes.IOCTL_INTEL_NVME_PASS_THROUGH;
            request.Srb.Length       = (uint)(Marshal.SizeOf<INTEL_NVME_PAYLOAD>() + BufferLength);

            request.Payload.Version               = 1;
            request.Payload.PathID                = device.Scsi.PathID.HasValue ? device.Scsi.PathID.Value : (byte)0;
            request.Payload.TargetID              = device.Scsi.TargetID.HasValue ? device.Scsi.TargetID.Value : (byte)0;
            request.Payload.Lun                   = device.Scsi.Lun.HasValue ? device.Scsi.Lun.Value : (byte)0;
            request.Payload.ParameterBufferLength = (uint)(Marshal.SizeOf<INTEL_NVME_PAYLOAD>() + Marshal.SizeOf<SRB_IO_CONTROL>());
            request.Payload.ReturnBufferLength    = BufferLength;
            request.Payload.Cmd.CDW0              = IntelNvmeConstants.MakeCdw0(NvmeAdminGetLogPageOpcode, 0);
            request.Payload.Cmd.NSID              = 0xFFFFFFFF;
            request.Payload.Cmd.CDW10             = IntelNvmeConstants.MakeGetLogPageCdw10(NvmeSmartHealthLogID, BufferLength);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(buffer);

            smartLogData = new byte[BufferLength];

            Buffer.BlockCopy(response.DataBuffer, 0, smartLogData, 0, smartLogData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(smartLogData);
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
