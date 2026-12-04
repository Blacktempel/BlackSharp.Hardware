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
    /// Discovers Intel NVMe entries exposed by the system.
    /// </summary>
    public static class IntelNvmeProbe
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
        /// Attempts to populate Intel NVMe data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateIntelNvmeData(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            // Intel's vendor log requires an administrative NVMe command, hence the writable device handle.
            var handle = ioControl.OpenDevice(
                device.DevicePath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            // Intel's legacy NVMe miniport commands require a writable controller handle and return identify/SMART pages separately.
            using (handle)
            {
                byte[] identifyData  = null;
                byte[] namespaceData = null;
                byte[] smartLogData  = null;

                var identifyOk  = TryIdentify         (ioControl, handle, device, out identifyData);
                var namespaceOk = TryIdentifyNamespace(ioControl, handle, device, out namespaceData);
                var smartOk     = TrySmartLog         (ioControl, handle, device, out smartLogData);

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
        /// Attempts to refresh Intel NVMe SMART log.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryRefreshIntelNvmeSmartLog(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            var handle = ioControl.OpenDevice(
                device.DevicePath,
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
                if (!TrySmartLog(ioControl, handle, device, out var smartLogData))
                {
                    return false;
                }

                // Retain the vendor payload and expose it through the common NVMe path before parsing sensors.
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
        /// Attempts to identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="controllerData">When this method returns, contains the controller data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentify(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, out byte[] controllerData)
        {
            return TryIdentifyData(ioControl, handle, device, 0, NvmeIdentifyControllerCns, out controllerData);
        }

        /// <summary>
        /// Attempts to identify data.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="namespaceID">The namespace identifier.</param>
        /// <param name="controllerOrNamespace">The controller or namespace used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyData(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            StorageDevice device,
            uint namespaceID,
            uint controllerOrNamespace,
            out byte[] data)
        {
            data = null;

            // The Intel miniport envelope carries a normal NVMe admin command. NSID and CNS distinguish controller and
            // namespace identify requests while the transfer layout remains identical.
            var request = CreateBaseRequest(device);

            request.Srb.Signature                 = IntelNvmeConstants.CreateIntelSignature();
            request.Srb.Length                    = (uint)(Marshal.SizeOf<INTEL_NVME_PAYLOAD>() + BufferLength);
            request.Payload.ParameterBufferLength = BufferLength;
            request.Payload.ReturnBufferLength    = BufferLength;
            request.Payload.Cmd.CDW0              = IntelNvmeConstants.MakeCdw0(NvmeAdminIdentifyOpcode, 0);
            request.Payload.Cmd.NSID              = namespaceID;
            request.Payload.Cmd.CDW10             = controllerOrNamespace;

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryIntelNvmePassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(buffer);

            // Some drivers report IOCTL success with a zero-filled payload for unsupported commands. Require observable
            // data before treating the probe as successful.
            data = new byte[BufferLength];

            Buffer.BlockCopy(response.DataBuffer, 0, data, 0, data.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(data);
        }

        /// <summary>
        /// Attempts to identify namespace.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="namespaceData">When this method returns, contains the namespace data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyNamespace(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, out byte[] namespaceData)
        {
            return TryIdentifyData(ioControl, handle, device, 1, NvmeIdentifyNamespaceCns, out namespaceData);
        }

        /// <summary>
        /// Attempts to SMART log.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TrySmartLog(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, out byte[] smartLogData)
        {
            smartLogData = null;

            // Namespace FFFFFFFF requests the controller-wide SMART/health log, which is the correct scope for aggregate
            // temperature, spare, and lifetime counters.
            var request = CreateBaseRequest(device);

            request.Srb.Signature                 = IntelNvmeConstants.CreateIntelSignature();
            request.Srb.Length                    = (uint)(Marshal.SizeOf<INTEL_NVME_PAYLOAD>() + BufferLength);
            request.Payload.ParameterBufferLength = BufferLength;
            request.Payload.ReturnBufferLength    = BufferLength;
            request.Payload.Cmd.CDW0              = IntelNvmeConstants.MakeCdw0(NvmeAdminGetLogPageOpcode, 0);
            request.Payload.Cmd.NSID              = 0xFFFFFFFF;
            request.Payload.Cmd.CDW10             = IntelNvmeConstants.MakeGetLogPageCdw10(NvmeSmartHealthLogID, BufferLength);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryIntelNvmePassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<INTEL_NVME_PASS_THROUGH>(buffer);

            smartLogData = new byte[BufferLength];

            Buffer.BlockCopy(response.DataBuffer, 0, smartLogData, 0, smartLogData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(smartLogData);
        }

        /// <summary>
        /// Creates base request.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>A new base request instance.</returns>
        private static INTEL_NVME_PASS_THROUGH CreateBaseRequest(StorageDevice device)
        {
            var request = INTEL_NVME_PASS_THROUGH.CreateDefault();

            request.Srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            request.Srb.Timeout      = 10;
            request.Payload.Version  = 1;
            request.Payload.PathID   = device.Scsi.PathID.HasValue ? device.Scsi.PathID.Value : (byte)0;
            request.Payload.TargetID = device.Scsi.TargetID.HasValue ? device.Scsi.TargetID.Value : (byte)0;
            request.Payload.Lun      = device.Scsi.Lun.HasValue ? device.Scsi.Lun.Value : (byte)0;

            return request;
        }

        #endregion
    }
}
