// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers standard ATA entries exposed by the system.
    /// </summary>
    public static class StandardAtaProbe
    {
        #region Fields

        /// <summary>
        /// Defines the fixed target master value used by this component.
        /// </summary>
        private const byte TargetMaster = 0xA0;

        /// <summary>
        /// Defines the fixed target slave value used by this component.
        /// </summary>
        private const byte TargetSlave = 0xB0;

        /// <summary>
        /// Defines the fixed ATA flags data in value used by this component.
        /// </summary>
        private const ushort AtaFlagsDataIn = 0x02;

        /// <summary>
        /// Stores the known SCSI signature entries used by this component.
        /// </summary>
        private static readonly byte[] ScsiSignature = Encoding.ASCII.GetBytes("SCSIDISK");

        #endregion

        #region Public

        /// <summary>
        /// Attempts to populate identify data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateIdentifyData(StorageDevice device, IStorageIoControl ioControl)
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
                byte[] identifyData = null;

                // Try master and slave targets across the native ATA, legacy IDE, DFP, and miniport contracts. The first
                // valid IDENTIFY sector is sufficient and determines no persistent transport preference by itself.
                if (TryIdentifyViaAtaPassThrough(ioControl, handle, TargetMaster, out identifyData)
                 || TryIdentifyViaAtaPassThrough(ioControl, handle, TargetSlave, out identifyData)
                 || TryIdentifyViaIdePassThrough(ioControl, handle, TargetMaster, out identifyData)
                 || TryIdentifyViaIdePassThrough(ioControl, handle, TargetSlave, out identifyData)
                 || TryIdentifyViaDfp(ioControl, handle, TargetMaster, out identifyData)
                 || TryIdentifyViaDfp(ioControl, handle, TargetSlave, out identifyData)
                 || TryIdentifyViaScsiMiniport(ioControl, handle, out identifyData))
                {
                    ApplyAtaIdentify(device, identifyData);

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies ATA identify.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="identifyData">The identify data used by the operation.</param>
        public static void ApplyAtaIdentify(StorageDevice device, byte[] identifyData)
        {
            if (identifyData == null || identifyData.Length < AtaProtocolConstants.SectorSize)
            {
                return;
            }

            var serial   = AtaStringDecoder.ReadIdentifySerial  (identifyData);
            var firmware = AtaStringDecoder.ReadIdentifyFirmware(identifyData);
            var model    = AtaStringDecoder.ReadIdentifyModel   (identifyData);

            // ATA strings are word-swapped and padded by firmware. Promote the decoded values because IDENTIFY is more
            // specific than generic PnP or SCSI bridge labels.
            if (!string.IsNullOrWhiteSpace(model))
            {
                device.ProductName = model;

                if (string.IsNullOrWhiteSpace(device.DisplayName) || device.DisplayName.Equals(StorageTextConstants.UnknownDisk, StringComparison.OrdinalIgnoreCase))
                {
                    device.DisplayName = model;
                }
            }

            if (!string.IsNullOrWhiteSpace(serial))
            {
                device.SerialNumber = serial;
            }

            if (!string.IsNullOrWhiteSpace(firmware))
            {
                device.ProductRevision = firmware;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to identify VIA ATA pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyViaAtaPassThrough(IStorageIoControl ioControl, SafeFileHandle handle, byte target, out byte[] identifyData)
        {
            return TryIdentifyViaAtaOrIdePassThrough(ioControl, handle, target, false, out identifyData);
        }

        /// <summary>
        /// Attempts to identify VIA ATA or ide pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="useIdePassThrough">The use ide pass through used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyViaAtaOrIdePassThrough(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            byte target,
            bool useIdePassThrough,
            out byte[] identifyData)
        {
            // Both IOCTLs consume the same embedded task-file layout; only the transport call differs after marshalling.
            identifyData = null;

            var request = ATA_PASS_THROUGH_EX_WITH_BUFFERS.CreateDefault();

            request.Apt.Length                        = (ushort)Marshal.SizeOf<ATA_PASS_THROUGH_EX>();
            request.Apt.TimeOutValue                  = 2;
            request.Apt.AtaFlags                      = AtaFlagsDataIn;
            request.Apt.DataTransferLength            = AtaProtocolConstants.SectorSize;
            request.Apt.DataBufferOffset              = (ulong)Marshal.OffsetOf<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(nameof(ATA_PASS_THROUGH_EX_WITH_BUFFERS.Buf)).ToInt64();
            request.Apt.CurrentTaskFile.bCommandReg   = AtaProtocolConstants.IdentifyDeviceCommand;
            request.Apt.CurrentTaskFile.bDriveHeadReg = target;

            var requestBuffer = MarshalExtensions.GetBytes(request);

            bool success = useIdePassThrough
                ? ioControl.TryIdePassThrough(handle, requestBuffer, requestBuffer, out _)
                : ioControl.TryAtaPassThrough(handle, requestBuffer, requestBuffer, out _);

            if (!success)
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(requestBuffer);

            // Copy the embedded response sector out of the mutable native buffer before returning it to parsers.
            identifyData = new byte[AtaProtocolConstants.SectorSize];

            Buffer.BlockCopy(response.Buf, 0, identifyData, 0, identifyData.Length);

            return true;
        }

        /// <summary>
        /// Attempts to identify VIA ide pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyViaIdePassThrough(IStorageIoControl ioControl, SafeFileHandle handle, byte target, out byte[] identifyData)
        {
            return TryIdentifyViaAtaOrIdePassThrough(ioControl, handle, target, true, out identifyData);
        }

        /// <summary>
        /// Attempts to identify VIA dfp.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyViaDfp(IStorageIoControl ioControl, SafeFileHandle handle, byte target, out byte[] identifyData)
        {
            identifyData = null;

            // Build the legacy DFP ATA task file for IDENTIFY DEVICE on the requested target.
            var input = SENDCMDINPARAMS.CreateDefault();

            input.cBufferSize                  = AtaProtocolConstants.SectorSize;
            input.irDriveRegs.bCommandReg      = AtaProtocolConstants.IdentifyDeviceCommand;
            input.irDriveRegs.bSectorCountReg  = 1;
            input.irDriveRegs.bSectorNumberReg = 1;
            input.irDriveRegs.bDriveHeadReg    = target;

            var inputBuffer  = MarshalExtensions.GetBytes(input);
            var outputBuffer = new byte[Marshal.SizeOf<SENDCMDOUTPARAMS>() + AtaProtocolConstants.SectorSize - 1];

            if (!ioControl.TrySmartReceiveDriveData(handle, inputBuffer, outputBuffer, out var bytesReturned))
            {
                return false;
            }

            // SENDCMDOUTPARAMS declares a one-byte trailing buffer, so payload data starts one byte before sizeof.
            int dataOffset = Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

            if (dataOffset + AtaProtocolConstants.SectorSize > outputBuffer.Length)
            {
                return false;
            }

            identifyData = new byte[AtaProtocolConstants.SectorSize];

            Buffer.BlockCopy(outputBuffer, dataOffset, identifyData, 0, identifyData.Length);

            return true;
        }

        /// <summary>
        /// Attempts to identify VIA SCSI miniport.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyViaScsiMiniport(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] identifyData)
        {
            // Wrap ATA IDENTIFY in the legacy miniport envelope used by controller drivers that do not expose direct pass-through handles.
            identifyData = null;

            if (!ioControl.TryGetScsiAddress(handle, out var scsiAddress))
            {
                return false;
            }

            var srb = new SRB_IO_CONTROL();

            srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            srb.Signature    = new byte[8];

            Array.Copy(ScsiSignature, srb.Signature, Math.Min(ScsiSignature.Length, srb.Signature.Length));

            srb.Timeout     = 2;
            srb.ControlCode = IoControlCodes.IOCTL_SCSI_MINIPORT_IDENTIFY;
            srb.Length      = (uint)(Marshal.SizeOf<SENDCMDOUTPARAMS>() + AtaProtocolConstants.SectorSize);

            var input = SENDCMDINPARAMS.CreateDefault();

            input.irDriveRegs.bCommandReg = AtaProtocolConstants.IdentifyDeviceCommand;
            input.bDriveNumber            = scsiAddress.TargetID;

            var srbBytes   = MarshalExtensions.GetBytes(srb);
            var inputBytes = MarshalExtensions.GetBytes(input);
            var buffer     = new byte[Marshal.SizeOf<SRB_IO_CONTROL>() + Marshal.SizeOf<SENDCMDOUTPARAMS>() + AtaProtocolConstants.SectorSize];

            Buffer.BlockCopy(srbBytes  , 0, buffer, 0              , srbBytes.Length  );
            Buffer.BlockCopy(inputBytes, 0, buffer, srbBytes.Length, inputBytes.Length);

            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var outputOffset = Marshal.SizeOf<SRB_IO_CONTROL>();
            int dataOffset   = outputOffset + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

            if (dataOffset + AtaProtocolConstants.SectorSize > buffer.Length)
            {
                return false;
            }

            identifyData = new byte[AtaProtocolConstants.SectorSize];

            Buffer.BlockCopy(buffer, dataOffset, identifyData, 0, identifyData.Length);

            return true;
        }

        #endregion
    }
}
