// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Reads NVMe admin data through the Intel SCSI miniport.
    /// </summary>
    internal static class IntelNvmeMiniport
    {
        #region Fields

        /// <summary>
        /// Specifies the SMART health information log size in bytes.
        /// </summary>
        private const int SmartLogLength = 512;

        /// <summary>
        /// Selects the NVMe Get Log Page admin command.
        /// </summary>
        private const byte GetLogPageOpcode = 0x02;

        /// <summary>
        /// Selects the NVMe Identify admin command.
        /// </summary>
        private const byte IdentifyOpcode = 0x06;

        /// <summary>
        /// Selects the Identify Controller structure.
        /// </summary>
        private const uint IdentifyControllerCns = 1;

        /// <summary>
        /// Selects the Identify Namespace structure.
        /// </summary>
        private const uint IdentifyNamespaceCns = 0;

        /// <summary>
        /// Selects the NVMe SMART health information log.
        /// </summary>
        private const byte SmartHealthLogID = 0x02;

        /// <summary>
        /// Specifies the timeout in seconds for the miniport request.
        /// </summary>
        private const uint TimeoutSeconds = 10;

        /// <summary>
        /// Identifies the queue and autosense flags in an SRB status.
        /// </summary>
        private const uint SrbStatusFlags = 0xC0;

        /// <summary>
        /// Identifies a completed SRB request.
        /// </summary>
        private const uint SrbStatusSuccess = 0x01;

        /// <summary>
        /// Stores the byte offset of the returned NVMe data.
        /// </summary>
        private static readonly int s_dataOffset = Marshal.OffsetOf<INTEL_NVME_PASS_THROUGH>(nameof(INTEL_NVME_PASS_THROUGH.DataBuffer)).ToInt32();

        /// <summary>
        /// Stores the byte offset of the miniport return code.
        /// </summary>
        private static readonly int s_returnCodeOffset = Marshal.OffsetOf<SRB_IO_CONTROL>(nameof(SRB_IO_CONTROL.ReturnCode)).ToInt32();

        #endregion

        #region Internal

        /// <summary>
        /// Reads the Identify Controller structure from the Intel miniport.
        /// </summary>
        /// <param name="ioControl">The storage I/O backend.</param>
        /// <param name="handle">The SCSI adapter handle.</param>
        /// <param name="signature">The miniport signature.</param>
        /// <param name="device">The disk that supplies the SCSI address.</param>
        /// <param name="data">Receives the structure on success. Receives <see langword="null"/> on failure.</param>
        /// <returns><see langword="true"/> if the miniport returned the structure.</returns>
        internal static bool TryIdentifyController(IStorageIoControl ioControl, SafeFileHandle handle, byte[] signature, StorageDevice device, out byte[] data)
        {
            return TryRead(ioControl, handle, signature, device, IdentifyOpcode, 0, IdentifyControllerCns, BufferSizeConstants.Size4K, out data);
        }

        /// <summary>
        /// Reads the Identify Namespace structure for namespace one.
        /// </summary>
        /// <param name="ioControl">The storage I/O backend.</param>
        /// <param name="handle">The SCSI adapter handle.</param>
        /// <param name="signature">The miniport signature.</param>
        /// <param name="device">The disk that supplies the SCSI address.</param>
        /// <param name="data">Receives the structure on success. Receives <see langword="null"/> on failure.</param>
        /// <returns><see langword="true"/> if the miniport returned the structure.</returns>
        internal static bool TryIdentifyNamespace(IStorageIoControl ioControl, SafeFileHandle handle, byte[] signature, StorageDevice device, out byte[] data)
        {
            return TryRead(ioControl, handle, signature, device, IdentifyOpcode, 1, IdentifyNamespaceCns, BufferSizeConstants.Size4K, out data);
        }

        /// <summary>
        /// Reads the controller-wide SMART health information log from the Intel miniport.
        /// </summary>
        /// <param name="ioControl">The storage I/O backend.</param>
        /// <param name="handle">The SCSI adapter handle.</param>
        /// <param name="signature">The miniport signature.</param>
        /// <param name="device">The disk that supplies the SCSI address.</param>
        /// <param name="data">Receives the log on success. Receives <see langword="null"/> on failure.</param>
        /// <returns><see langword="true"/> if the miniport returned the log.</returns>
        internal static bool TryReadSmartLog(IStorageIoControl ioControl, SafeFileHandle handle, byte[] signature, StorageDevice device, out byte[] data)
        {
            var cdw10 = IntelNvmeConstants.MakeGetLogPageCdw10(SmartHealthLogID, SmartLogLength);

            return TryRead(ioControl, handle, signature, device, GetLogPageOpcode, uint.MaxValue, cdw10, SmartLogLength, out data);
        }

        #endregion

        #region Private

        /// <summary>
        /// Sends an Intel miniport command and copies its returned data.
        /// </summary>
        /// <param name="ioControl">The storage I/O backend.</param>
        /// <param name="handle">The SCSI adapter handle.</param>
        /// <param name="signature">The miniport signature.</param>
        /// <param name="device">The disk that supplies the SCSI address.</param>
        /// <param name="opcode">The NVMe admin opcode.</param>
        /// <param name="namespaceID">The NVMe namespace identifier.</param>
        /// <param name="cdw10">The value of NVMe command DWORD 10.</param>
        /// <param name="dataLength">The expected data size in bytes.</param>
        /// <param name="data">Receives the command data on success. Receives <see langword="null"/> on failure.</param>
        /// <returns><see langword="true"/> for a complete, nonempty reply with a successful miniport status.</returns>
        private static bool TryRead(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            byte[] signature,
            StorageDevice device,
            byte opcode,
            uint namespaceID,
            uint cdw10,
            int dataLength,
            out byte[] data)
        {
            data = null;

            if (StorageProbeIoScope.ShouldStop(ioControl))
            {
                return false;
            }

            var request = INTEL_NVME_PASS_THROUGH.CreateDefault();

            request.Srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            request.Srb.Signature    = signature;
            request.Srb.Timeout      = TimeoutSeconds;
            request.Srb.ControlCode  = IoControlCodes.IOCTL_INTEL_NVME_PASS_THROUGH;
            request.Srb.Length       = (uint)(Marshal.SizeOf<INTEL_NVME_PAYLOAD>() + BufferSizeConstants.Size4K);

            request.Payload.Version               = 1;
            request.Payload.PathID                = device.Scsi.PathID.GetValueOrDefault();
            request.Payload.TargetID              = device.Scsi.TargetID.GetValueOrDefault();
            request.Payload.Lun                   = device.Scsi.Lun.GetValueOrDefault();
            request.Payload.ParameterBufferLength = (uint)s_dataOffset;
            request.Payload.ReturnBufferLength    = BufferSizeConstants.Size4K;
            request.Payload.Cmd.CDW0              = IntelNvmeConstants.MakeCdw0(opcode, 0);
            request.Payload.Cmd.NSID              = namespaceID;
            request.Payload.Cmd.CDW10             = cdw10;

            var buffer = MarshalExtensions.GetBytes(request);

            // The miniport can return fewer bytes than the packet can hold.
            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned)
             || bytesReturned < s_dataOffset + dataLength
             || bytesReturned > buffer.Length)
            {
                return false;
            }

            // Some miniport replies leave the initialized status untouched.
            var status = buffer.ToUInt32LittleEndian(s_returnCodeOffset);

            if (status != 0 && (status & ~SrbStatusFlags) != SrbStatusSuccess)
            {
                return false;
            }

            var payload = new byte[dataLength];
            Buffer.BlockCopy(buffer, s_dataOffset, payload, 0, payload.Length);

            // Some miniports return a zero-filled page for an unsupported request.
            if (!NvmeProbeUtil.HasAnyNonZeroByte(payload))
            {
                return false;
            }

            data = payload;

            return true;
        }

        #endregion
    }
}
