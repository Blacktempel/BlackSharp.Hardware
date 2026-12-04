// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers vroc NVMe pass through entries exposed by the system.
    /// </summary>
    public static class VrocNvmePassThroughProbe
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of buffer length.
        /// </summary>
        private const int BufferLength = 4096;

        /// <summary>
        /// Defines the expected size of SMART log length.
        /// </summary>
        private const int SmartLogLength = 512;

        /// <summary>
        /// Defines the fixed NVMe pass through srb I/O code value used by this component.
        /// </summary>
        private const uint NvmePassThroughSrbIoCode = 0xE0002000;

        /// <summary>
        /// Defines the fixed NVMe from device to host value used by this component.
        /// </summary>
        private const uint NvmeFromDeviceToHost = 2;

        /// <summary>
        /// Defines the maximum duration allowed for NVMe pass through timeout seconds.
        /// </summary>
        private const uint NvmePassThroughTimeoutSeconds = 40;

        /// <summary>
        /// Defines the fixed NVMe admin identify opcode value used by this component.
        /// </summary>
        private const byte NvmeAdminIdentifyOpcode = 0x06;

        /// <summary>
        /// Defines the fixed NVMe admin get log page opcode value used by this component.
        /// </summary>
        private const byte NvmeAdminGetLogPageOpcode = 0x02;

        /// <summary>
        /// Defines the fixed NVMe namespace ID controller value used by this component.
        /// </summary>
        private const uint NvmeNamespaceIDController = 0;

        /// <summary>
        /// Defines the fixed NVMe namespace ID one value used by this component.
        /// </summary>
        private const uint NvmeNamespaceIDOne = 1;

        /// <summary>
        /// Defines the fixed NVMe namespace ID all value used by this component.
        /// </summary>
        private const uint NvmeNamespaceIDAll = 0xFFFFFFFF;

        /// <summary>
        /// Defines the fixed NVMe identify namespace cns value used by this component.
        /// </summary>
        private const uint NvmeIdentifyNamespaceCns = 0;

        /// <summary>
        /// Defines the fixed NVMe identify controller cns value used by this component.
        /// </summary>
        private const uint NvmeIdentifyControllerCns = 1;

        /// <summary>
        /// Defines the fixed NVMe SMART log CDW10 value used by this component.
        /// </summary>
        private const uint NvmeSmartLogCdw10 = 0x007F0002;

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
            // This request format belongs to Intel VROC only. Sending it to an arbitrary SCSI port can be slow and
            // some third-party miniports do not reject unknown signatures cleanly.
            if (device == null || ioControl == null || device.Controller.Family != StorageControllerFamily.IntelVroc || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

            var scsiPortPath = StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value);

            // VROC routes member commands through the controller object rather than the disk interface returned by
            // PnP. Read/write access is required by the miniport even though the NVMe commands below only read data.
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
                bool any = false;

                // Namespace identity supplies capacity and LBA format independently of controller identity. Keep a
                // partial success because firmware versions differ in which identify command they permit.
                if (TryReadNamespaceIdentify(ioControl, handle, device, out var namespaceData))
                {
                    device.Nvme.IdentifyNamespaceData = namespaceData;

                    NvmeNamespaceParser.ApplyNamespaceData(device, namespaceData);

                    any = true;
                }

                if (TryReadControllerIdentify(ioControl, handle, device, out var controllerData))
                {
                    // Preserve the raw page for reports before decoding its fixed-width, space-padded strings.
                    device.Nvme.IdentifyControllerData = controllerData;

                    IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(device, controllerData);

                    any = true;
                }

                if (TryReadSmartLog(ioControl, handle, device, out var smartLogData))
                {
                    // The VROC path returns the standard NVMe health page in the same buffer used by Intel's
                    // extension path, so both consumers intentionally reference the captured bytes.
                    device.Nvme.SmartLogData      = smartLogData;
                    device.Nvme.IntelSmartLogData = smartLogData;

                    NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                    device.SupportsSmart = true;
                    any                  = true;
                }

                if (any)
                {
                    // Reclassify only after a valid NVMe page was returned. A matching VROC controller alone does
                    // not prove that this particular member is NVMe rather than SATA.
                    device.TransportKind       = StorageTransportKind.Nvme;
                    device.BusType             = StorageBusType.Nvme;
                    device.AlternateDevicePath = scsiPortPath;

                    if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                    {
                        device.Controller.Kind = "NVMe RAID";
                    }

                    ProbeTraceRecorder.Add(device, "VROC path: NVMe pass-through succeeded with NvmeRAID request layout.");
                }

                return any;
            }
        }

        /// <summary>
        /// Attempts to refresh SMART log.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryRefreshSmartLog(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || device.Controller.Family != StorageControllerFamily.IntelVroc || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

            // Use the same controller path as initial discovery; the member disk path does not expose this private
            // miniport IOCTL and can disappear while the RAID volume remains mounted.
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
                // Do not clear the previous health sample on a transient command failure. Callers can distinguish
                // staleness from an actual zero-valued health counter via the return value.
                if (!TryReadSmartLog(ioControl, handle, device, out var smartLogData))
                {
                    return false;
                }

                device.Nvme.SmartLogData      = smartLogData;
                device.Nvme.IntelSmartLogData = smartLogData;

                NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                device.SupportsSmart       = true;
                device.TransportKind       = StorageTransportKind.Nvme;
                device.BusType             = StorageBusType.Nvme;
                device.AlternateDevicePath = scsiPortPath;

                return true;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read controller identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="controllerData">When this method returns, contains the controller data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadControllerIdentify(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, out byte[] controllerData)
        {
            return TryRead(
                ioControl,
                handle,
                device,
                NvmeAdminIdentifyOpcode,
                NvmeNamespaceIDController,
                NvmeIdentifyControllerCns,
                BufferLength,
                out controllerData);
        }

        /// <summary>
        /// Attempts to read namespace identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="namespaceData">When this method returns, contains the namespace data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadNamespaceIdentify(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, out byte[] namespaceData)
        {
            return TryRead(
                ioControl,
                handle,
                device,
                NvmeAdminIdentifyOpcode,
                NvmeNamespaceIDOne,
                NvmeIdentifyNamespaceCns,
                BufferLength,
                out namespaceData);
        }

        /// <summary>
        /// Attempts to read SMART log.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartLog(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, out byte[] smartLogData)
        {
            return TryRead(
                ioControl,
                handle,
                device,
                NvmeAdminGetLogPageOpcode,
                NvmeNamespaceIDAll,
                NvmeSmartLogCdw10,
                SmartLogLength,
                out smartLogData);
        }

        /// <summary>
        /// Attempts to read.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="opcode">The opcode used by the operation.</param>
        /// <param name="namespaceID">The namespace identifier.</param>
        /// <param name="commandDword10">The command dword 10 used by the operation.</param>
        /// <param name="resultLength">The result length produced by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryRead(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            StorageDevice device,
            uint opcode,
            uint namespaceID,
            uint commandDword10,
            int resultLength,
            out byte[] data)
        {
            data = null;

            var request = CreateBaseRequest(device);

            // NVMe command dwords are stored as a 16-entry host-endian array in the VROC ABI. Only opcode,
            // namespace and CDW10 vary between the three read operations supported here.
            request.NVMeCmd[0]    = opcode;
            request.NVMeCmd[1]    = namespaceID;
            request.NVMeCmd[10]   = commandDword10;

            // VROC expects a non-zero seed byte even for device-to-host transfers; a fully zeroed data area may be
            // treated as an uninitialized request by older miniports.
            request.DataBuffer[0] = 1;

            return Execute(ioControl, handle, request, resultLength, out data);
        }

        /// <summary>
        /// Creates base request.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>A new base request instance.</returns>
        private static NVME_PASS_THROUGH_IOCTL CreateBaseRequest(StorageDevice device)
        {
            var request = NVME_PASS_THROUGH_IOCTL.CreateDefault();

            // SRB_IO_CONTROL wraps the private payload. Header length excludes the signature-specific body while
            // Length covers everything after the common SRB header.
            request.SrbIoCtrl.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            request.SrbIoCtrl.Signature    = IntelRaidMiniportConstants.CreateNvmeRaidSignature();
            request.SrbIoCtrl.Timeout      = NvmePassThroughTimeoutSeconds;
            request.SrbIoCtrl.ControlCode  = NvmePassThroughSrbIoCode;
            request.SrbIoCtrl.Length       = (uint)(Marshal.SizeOf<NVME_PASS_THROUGH_IOCTL>() - Marshal.SizeOf<SRB_IO_CONTROL>());

            // Despite its name, ReturnCode is an input selector in this ABI and encodes the target member address.
            request.SrbIoCtrl.ReturnCode = BuildReturnCode(device);

            // Admin commands execute on queue zero and transfer data from the member to the host buffer.
            request.Direction       = NvmeFromDeviceToHost;
            request.QueueID         = 0;
            request.MetaDataLen     = 0;
            request.DataBufferLen   = (uint)request.DataBuffer.Length;
            request.ReturnBufferLen = (uint)Marshal.SizeOf<NVME_PASS_THROUGH_IOCTL>();

            return request;
        }

        /// <summary>
        /// Builds return code.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The constructed return code value.</returns>
        private static uint BuildReturnCode(StorageDevice device)
        {
            var path   = device.Scsi.PathID.GetValueOrDefault();
            var target = device.Scsi.TargetID.GetValueOrDefault();
            var lun    = device.Scsi.Lun.GetValueOrDefault();

            // The 0x86 prefix selects VROC's NvmeRAID command family; the remaining bytes mirror SCSI
            // path/target/LUN addressing used by the controller enumeration.
            return 0x86000000u + ((uint)path << 16) + ((uint)target << 8) + lun;
        }

        /// <summary>
        /// Processes execute for the vroc NVMe pass through component.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="resultLength">The result length produced by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool Execute(IStorageIoControl ioControl, SafeFileHandle handle, NVME_PASS_THROUGH_IOCTL request, int resultLength, out byte[] data)
        {
            data = null;

            // Marshal a single in/out buffer because the miniport overwrites the request structure with its
            // response. Using separate buffers would lose the returned embedded DataBuffer on Windows.
            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<NVME_PASS_THROUGH_IOCTL>(buffer);

            // Some VROC versions report IOCTL success for an unsupported member but leave the data page untouched.
            // Treat that case as a probe miss so the dispatcher can try another protocol.
            if (!NvmeProbeUtil.HasAnyNonZeroByte(response.DataBuffer))
            {
                return false;
            }

            var copyLength = Math.Min(resultLength, response.DataBuffer.Length);

            // Return only the requested NVMe page; the fixed miniport buffer is larger than several log pages.
            data = new byte[copyLength];

            Buffer.BlockCopy(response.DataBuffer, 0, data, 0, copyLength);

            return true;
        }

        #endregion
    }
}
