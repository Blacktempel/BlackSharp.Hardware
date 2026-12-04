// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers mega raid miniport entries exposed by the system.
    /// </summary>
    internal static class MegaRaidMiniportProbe
    {
        #region Fields

        /// <summary>
        /// Defines the fixed mfi cmd pd SCSI I/O value used by this component.
        /// </summary>
        private const byte MfiCmdPdScsiIo = 0x04;

        /// <summary>
        /// Defines the fixed mfi cmd dcmd value used by this component.
        /// </summary>
        private const byte MfiCmdDcmd = 0x05;

        /// <summary>
        /// Defines the fixed mfi stat ok value used by this component.
        /// </summary>
        private const byte MfiStatOk = 0x00;

        /// <summary>
        /// Defines the fixed mfi frame dir none value used by this component.
        /// </summary>
        private const ushort MfiFrameDirNone = 0x0000;

        /// <summary>
        /// Defines the fixed mfi frame dir read value used by this component.
        /// </summary>
        private const ushort MfiFrameDirRead = 0x0010;

        /// <summary>
        /// Defines the fixed mfi dcmd pd get list value used by this component.
        /// </summary>
        private const uint MfiDcmdPdGetList = 0x02010000;

        /// <summary>
        /// Defines the fixed ATA pass through 12 value used by this component.
        /// </summary>
        private const byte AtaPassThrough12 = 0xA1;

        /// <summary>
        /// Defines the fixed ATA pass through 12 protocol pio data in value used by this component.
        /// </summary>
        private const byte AtaPassThrough12ProtocolPioDataIn = 0x08;

        /// <summary>
        /// Defines the fixed ATA pass through 12 transfer flags value used by this component.
        /// </summary>
        private const byte AtaPassThrough12TransferFlags = 0x0E;

        /// <summary>
        /// Defines the fixed SMART command value used by this component.
        /// </summary>
        private const byte SmartCommand = 0xB0;

        /// <summary>
        /// Defines the fixed SMART read data subcommand value used by this component.
        /// </summary>
        private const byte SmartReadDataSubcommand = 0xD0;

        /// <summary>
        /// Defines the fixed SMART read threshold subcommand value used by this component.
        /// </summary>
        private const byte SmartReadThresholdSubcommand = 0xD1;

        /// <summary>
        /// Defines the fixed SMART sector number value used by this component.
        /// </summary>
        private const byte SmartSectorNumber = 0x00;

        /// <summary>
        /// Defines the fixed SMART cylinder low value used by this component.
        /// </summary>
        private const byte SmartCylinderLow = 0x4F;

        /// <summary>
        /// Defines the fixed SMART cylinder high value used by this component.
        /// </summary>
        private const byte SmartCylinderHigh = 0xC2;

        /// <summary>
        /// Defines the fixed SMART drive head value used by this component.
        /// </summary>
        private const byte SmartDriveHead = 0x00;

        /// <summary>
        /// Defines the fixed mega raid pass through initial status value used by this component.
        /// </summary>
        private const byte MegaRaidPassThroughInitialStatus = 0xFF;

        /// <summary>
        /// Defines the expected size of identify buffer length.
        /// </summary>
        private const int IdentifyBufferLength = 512;

        /// <summary>
        /// Defines the expected size of SMART buffer length.
        /// </summary>
        private const int SmartBufferLength = 512;

        /// <summary>
        /// Defines the expected size of initial physical drive list length.
        /// </summary>
        private const int InitialPhysicalDriveListLength = 1024;

        /// <summary>
        /// Stores the known miniport signatures entries used by this component.
        /// </summary>
        private static readonly string[] MiniportSignatures =
        {
            "LSILOGIC",
            "MEGARAID"
        };

        #endregion

        #region Public

        /// <summary>
        /// Attempts to populate.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulate(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null)
            {
                return false;
            }

            if (!TryResolvePortAndTarget(device, ioControl, out var portNumber, out var targetID))
            {
                return false;
            }

            // Resolve the logical target once, then combine controller DCMD metadata with ATA passthrough data when available.
            var handle = ioControl.OpenDevice(
                StoragePathBuilder.BuildScsiPortPath(portNumber),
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
                var identityOk = TryReadAtaIdentifyFromHandle(ioControl, handle, targetID, out var identifyData);
                var smartOk    = TryReadSmartFromHandle(ioControl, handle, targetID, out var smartData, out var smartThresholds);

                if (!identityOk && !smartOk)
                {
                    return false;
                }

                device.TransportKind     = StorageTransportKind.Raid;
                device.BusType           = StorageBusType.RAID;
                device.Controller.Family = StorageControllerFamily.MegaRaid;
                device.Controller.Kind   = ControllerKindNames.MegaRaid;

                if (string.IsNullOrWhiteSpace(device.Controller.Class))
                {
                    device.Controller.Class = ControllerClassNames.ScsiAdapter;
                }

                if (identityOk)
                {
                    StandardAtaProbe.ApplyAtaIdentify(device, identifyData);
                }

                if (smartOk)
                {
                    var attributes = SmartProbe.ParseSmartPages(smartData, smartThresholds);

                    if (attributes.Count > 0)
                    {
                        device.SupportsSmart   = true;
                        device.SmartAttributes = attributes;
                    }
                }

                device.ProbeTrace.Add($"MegaRAID miniport pass-through succeeded: port = {portNumber}, target = {targetID}.");

                return true;
            }
        }

        /// <summary>
        /// Attempts to get physical drive list.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="portNumber">The port number used by the operation.</param>
        /// <param name="addresses">When this method returns, contains the addresses result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPhysicalDriveList(IStorageIoControl ioControl, byte portNumber, out List<MegaRaidPhysicalDriveAddress> addresses)
        {
            addresses = new List<MegaRaidPhysicalDriveAddress>();

            if (ioControl == null)
            {
                return false;
            }

            var handle = ioControl.OpenDevice(
                StoragePathBuilder.BuildScsiPortPath(portNumber),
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
                int listLength = InitialPhysicalDriveListLength;

                // Retry the drive-list command with a resized buffer until the complete controller response fits.
                for (int attempt = 0; attempt < 4; ++attempt)
                {
                    if (!SendDcmd(ioControl, handle, MfiDcmdPdGetList, listLength, out var listData))
                    {
                        return false;
                    }

                    var headerLength = Marshal.SizeOf<MEGARAID_PHYSICAL_DRIVE_LIST_HEADER>();

                    if (listData.Length < headerLength)
                    {
                        return false;
                    }

                    var header =
                        MarshalExtensions.FromBytes<MEGARAID_PHYSICAL_DRIVE_LIST_HEADER>(listData, 0);

                    if (header.Size > listLength && header.Size <= MegaRaidMiniportConstants.DataBufferLength)
                    {
                        listLength = (int)header.Size;
                        continue;
                    }

                    var addressLength  = Marshal.SizeOf<MEGARAID_PHYSICAL_DRIVE_ADDRESS>();
                    var availableCount = Math.Min((int)header.Count, Math.Max(0, (listData.Length - headerLength) / addressLength));

                    // Decode physical-drive addresses that fit in the response, excluding the controller pseudo-device.
                    for (int index = 0; index < availableCount; ++index)
                    {
                        int offset = headerLength + index * addressLength;
                        var nativeAddress =
                            MarshalExtensions.FromBytes<MEGARAID_PHYSICAL_DRIVE_ADDRESS>(listData, offset);

                        // The MegaRAID list includes the controller itself as a non-disk device.
                        if (nativeAddress.ScsiDevType > 0)
                        {
                            continue;
                        }

                        var address = new MegaRaidPhysicalDriveAddress
                        {
                            DeviceID          = nativeAddress.DeviceID,
                            EnclosureDeviceID = nativeAddress.EnclDeviceID,
                            EnclosureIndex    = nativeAddress.EnclIndex,
                            Slot              = nativeAddress.SlotNumber,
                            ScsiDeviceType    = nativeAddress.ScsiDevType,
                            ConnectPortBitmap = nativeAddress.ConnectPortBitmap,
                            SasAddress0       = nativeAddress.SasAddr != null && nativeAddress.SasAddr.Length > 0 ? nativeAddress.SasAddr[0] : 0,
                            SasAddress1 = nativeAddress.SasAddr != null && nativeAddress.SasAddr.Length > 1 ? nativeAddress.SasAddr[1] : 0
                        };

                        addresses.Add(address);
                    }

                    return addresses.Count > 0;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to read ATA identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="portNumber">The port number used by the operation.</param>
        /// <param name="targetID">The target ID used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryReadAtaIdentify(IStorageIoControl ioControl, byte portNumber, byte targetID, out byte[] identifyData)
        {
            identifyData = null;

            if (ioControl == null)
            {
                return false;
            }

            var handle = ioControl.OpenDevice(
                StoragePathBuilder.BuildScsiPortPath(portNumber),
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
                return TryReadAtaIdentifyFromHandle(ioControl, handle, targetID, out identifyData);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to resolve port and target.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="portNumber">When this method returns, contains the port number result.</param>
        /// <param name="targetID">When this method returns, contains the target ID result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryResolvePortAndTarget(StorageDevice device, IStorageIoControl ioControl, out byte portNumber, out byte targetID)
        {
            // Prefer the discovered port and target, consulting miniport metadata only when either address is missing.
            portNumber = 0;
            targetID   = 0;

            if (device.Scsi.PortNumber.HasValue && device.Scsi.TargetID.HasValue)
            {
                portNumber = device.Scsi.PortNumber.Value;
                targetID   = device.Scsi.TargetID.Value;

                return true;
            }

            if (!string.IsNullOrWhiteSpace(device.DevicePath))
            {
                var handle = ioControl.OpenDevice(
                    device.DevicePath,
                    DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                    FileShareMode.ReadWrite,
                    FileCreationDisposition.OpenExisting,
                    FileFlagsAndAttributes.Normal);

                if (handle != null && !handle.IsInvalid)
                {
                    using (handle)
                    {
                        if (ioControl.TryGetScsiAddress(handle, out var scsiAddress))
                        {
                            portNumber             = scsiAddress.PortNumber;
                            targetID               = scsiAddress.TargetID;
                            device.Scsi.PortNumber = portNumber;
                            device.Scsi.PathID     = scsiAddress.PathID;
                            device.Scsi.TargetID   = targetID;
                            device.Scsi.Lun        = scsiAddress.Lun;

                            return true;
                        }
                    }
                }
            }

            if (!device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

            if (!TryGetPhysicalDriveList(ioControl, device.Scsi.PortNumber.Value, out var addresses) || addresses.Count != 1)
            {
                return false;
            }

            if (addresses[0].DeviceID > byte.MaxValue)
            {
                return false;
            }

            portNumber           = device.Scsi.PortNumber.Value;
            targetID             = (byte)addresses[0].DeviceID;
            device.Scsi.TargetID = targetID;

            return true;
        }

        /// <summary>
        /// Attempts to read ATA identify from handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="targetID">The target ID used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadAtaIdentifyFromHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte targetID, out byte[] identifyData)
        {
            identifyData = null;

            var cdb = CreateAtaPassThrough12Cdb
            (
                0x00,
                0x01,
                0x00,
                0x00,
                0x00,
                0x00,
                AtaProtocolConstants.IdentifyDeviceCommand
            );

            if (!SendAtaPassThrough(ioControl, handle, targetID, cdb, 12, IdentifyBufferLength, out var data))
            {
                return false;
            }

            identifyData = data;

            return true;
        }

        /// <summary>
        /// Attempts to read SMART from handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="targetID">The target ID used by the operation.</param>
        /// <param name="smartData">When this method returns, contains the SMART data result.</param>
        /// <param name="smartThresholds">When this method returns, contains the SMART thresholds result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartFromHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte targetID, out byte[] smartData, out byte[] smartThresholds)
        {
            smartData       = null;
            smartThresholds = null;

            return TryReadSmartPageFromHandle(ioControl, handle, targetID, SmartReadDataSubcommand, out smartData)
                && TryReadSmartPageFromHandle(ioControl, handle, targetID, SmartReadThresholdSubcommand, out smartThresholds);
        }

        /// <summary>
        /// Attempts to read SMART page from handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="targetID">The target ID used by the operation.</param>
        /// <param name="subcommand">The subcommand used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartPageFromHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte targetID, byte subcommand, out byte[] data)
        {
            data = null;

            var cdb = CreateAtaPassThrough12Cdb
            (
                subcommand,
                0x01,
                SmartSectorNumber,
                SmartCylinderLow,
                SmartCylinderHigh,
                SmartDriveHead,
                SmartCommand
            );

            if (!SendAtaPassThrough(ioControl, handle, targetID, cdb, 12, SmartBufferLength, out var page))
            {
                return false;
            }

            data = page;

            return true;
        }

        /// <summary>
        /// Sends dcmd.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="opcode">The opcode used by the operation.</param>
        /// <param name="dataLength">The data length used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SendDcmd(IStorageIoControl ioControl, SafeFileHandle handle, uint opcode, int dataLength, out byte[] data)
        {
            data = null;

            if (dataLength <= 0 || dataLength > MegaRaidMiniportConstants.DataBufferLength)
            {
                return false;
            }

            // Driver generations recognize different SRB signatures, so retry the same DCMD packet with each known signature.
            foreach (var signature in MiniportSignatures)
            {
                var request = MEGARAID_DCOMD_IOCTL.Create(signature, (uint)dataLength);

                request.Mpt.Cmd                = MfiCmdDcmd;
                request.Mpt.Flags              = MfiFrameDirNone;
                request.Mpt.TimeOutValue       = 0;
                request.Mpt.DataTransferLength = (uint)dataLength;
                request.Mpt.Opcode             = opcode;

                var requestBuffer  = MarshalExtensions.GetBytes(request);
                var responseBuffer = new byte[requestBuffer.Length];

                if (!ioControl.TryScsiMiniport(handle, requestBuffer, responseBuffer, out var bytesReturned))
                {
                    continue;
                }

                int minimumResponseLength = Marshal.SizeOf<SRB_IO_CONTROL>() + Marshal.SizeOf<MEGARAID_DCOMD>();

                if (bytesReturned < minimumResponseLength)
                {
                    continue;
                }

                var response = MarshalExtensions.FromBytes<MEGARAID_DCOMD_IOCTL>(responseBuffer);

                if (response.Mpt.CmdStatus != MfiStatOk)
                {
                    continue;
                }

                var dataOffset     = GetDcmdDataOffset();
                var transferLength = GetValidTransferLength(response.Mpt.DataTransferLength, dataLength);

                if (bytesReturned - dataOffset < transferLength)
                {
                    continue;
                }

                data = CopyDataBuffer(response.DataBuf, transferLength);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Sends ATA pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="targetID">The target ID used by the operation.</param>
        /// <param name="cdb">The cdb used by the operation.</param>
        /// <param name="cdbLength">The cdb length used by the operation.</param>
        /// <param name="dataLength">The data length used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SendAtaPassThrough(IStorageIoControl ioControl, SafeFileHandle handle, byte targetID, byte[] cdb, byte cdbLength, int dataLength, out byte[] data)
        {
            data = null;

            if (cdb == null || cdbLength == 0 || cdbLength > 16 || cdb.Length < cdbLength || dataLength <= 0 || dataLength > MegaRaidMiniportConstants.DataBufferLength)
            {
                return false;
            }

            // Send the physical-disk CDB through each supported miniport signature until one driver contract accepts it.
            foreach (var signature in MiniportSignatures)
            {
                var request = MEGARAID_PASS_THROUGH_IOCTL.Create(signature, (uint)dataLength);

                request.Mpt.Cmd                = MfiCmdPdScsiIo;
                request.Mpt.CmdStatus          = MegaRaidPassThroughInitialStatus;
                request.Mpt.ScsiStatus         = 0x00;
                request.Mpt.TargetID           = targetID;
                request.Mpt.Lun                = 0;
                request.Mpt.CdbLength          = cdbLength;
                request.Mpt.TimeOutValue       = 0;
                request.Mpt.Flags              = MfiFrameDirRead;
                request.Mpt.DataTransferLength = (uint)dataLength;

                Buffer.BlockCopy(cdb, 0, request.Mpt.Cdb, 0, cdbLength);

                var requestBuffer  = MarshalExtensions.GetBytes(request);
                var responseBuffer = new byte[requestBuffer.Length];

                if (!ioControl.TryScsiMiniport(handle, requestBuffer, responseBuffer, out var bytesReturned))
                {
                    continue;
                }

                int minimumResponseLength = Marshal.SizeOf<SRB_IO_CONTROL>() + Marshal.SizeOf<MEGARAID_PASS_THROUGH>();

                if (bytesReturned < minimumResponseLength)
                {
                    continue;
                }

                var response = MarshalExtensions.FromBytes<MEGARAID_PASS_THROUGH_IOCTL>(responseBuffer);

                if (response.Mpt.CmdStatus != MfiStatOk)
                {
                    continue;
                }

                var dataOffset     = GetPassThroughDataOffset();
                var transferLength = GetValidTransferLength(response.Mpt.DataTransferLength, dataLength);

                if (bytesReturned - dataOffset < transferLength)
                {
                    continue;
                }

                data = CopyDataBuffer(response.DataBuf, transferLength);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Creates ATA pass through 12 cdb.
        /// </summary>
        /// <param name="features">The features used by the operation.</param>
        /// <param name="sectorCount">The sector count used by the operation.</param>
        /// <param name="lbaLow">The lba low used by the operation.</param>
        /// <param name="lbaMid">The lba mid used by the operation.</param>
        /// <param name="lbaHigh">The lba high used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>The newly created ATA pass through 12 cdb entries.</returns>
        private static byte[] CreateAtaPassThrough12Cdb(byte features, byte sectorCount, byte lbaLow, byte lbaMid, byte lbaHigh, byte device, byte command)
        {
            var cdb = new byte[16];

            cdb[0] = AtaPassThrough12;
            cdb[1] = AtaPassThrough12ProtocolPioDataIn;
            cdb[2] = AtaPassThrough12TransferFlags;
            cdb[3] = features;
            cdb[4] = sectorCount;
            cdb[5] = lbaLow;
            cdb[6] = lbaMid;
            cdb[7] = lbaHigh;
            cdb[8] = device;
            cdb[9] = command;

            return cdb;
        }

        /// <summary>
        /// Retrieves valid transfer length.
        /// </summary>
        /// <param name="reportedTransferLength">The reported transfer length used by the operation.</param>
        /// <param name="requestedLength">The requested length used by the operation.</param>
        /// <returns>The requested valid transfer length.</returns>
        private static int GetValidTransferLength(uint reportedTransferLength, int requestedLength)
        {
            if (reportedTransferLength == 0 || reportedTransferLength > MegaRaidMiniportConstants.DataBufferLength)
            {
                return requestedLength;
            }

            return Math.Min((int)reportedTransferLength, requestedLength);
        }

        /// <summary>
        /// Copies data buffer.
        /// </summary>
        /// <param name="dataBuffer">The data buffer used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The copy data buffer entries.</returns>
        private static byte[] CopyDataBuffer(byte[] dataBuffer, int length)
        {
            if (dataBuffer == null || length <= 0)
            {
                return null;
            }

            var count = Math.Min(length, dataBuffer.Length);
            var data  = new byte[count];

            Buffer.BlockCopy(dataBuffer, 0, data, 0, count);

            return data;
        }

        /// <summary>
        /// Retrieves dcmd data offset.
        /// </summary>
        /// <returns>The requested dcmd data offset.</returns>
        private static int GetDcmdDataOffset()
        {
            return Marshal.SizeOf<MEGARAID_DCOMD_IOCTL>() - MegaRaidMiniportConstants.DataBufferLength;
        }

        /// <summary>
        /// Retrieves pass through data offset.
        /// </summary>
        /// <returns>The requested pass through data offset.</returns>
        private static int GetPassThroughDataOffset()
        {
            return Marshal.SizeOf<MEGARAID_PASS_THROUGH_IOCTL>() - MegaRaidMiniportConstants.DataBufferLength;
        }

        #endregion
    }
}
