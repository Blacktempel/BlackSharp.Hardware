// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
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
    /// Discovers SCSI miniport port entries exposed by the system.
    /// </summary>
    public static class ScsiMiniportPortProbe
    {
        #region Fields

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
        /// Defines the fixed SMART enable operations subcommand value used by this component.
        /// </summary>
        private const byte SmartEnableOperationsSubcommand = 0xD8;

        /// <summary>
        /// Defines the fixed SMART cylinder low value used by this component.
        /// </summary>
        private const byte SmartCylinderLow = 0x4F;

        /// <summary>
        /// Defines the fixed SMART cylinder high value used by this component.
        /// </summary>
        private const byte SmartCylinderHigh = 0xC2;

        /// <summary>
        /// Defines the fixed sector bytes value used by this component.
        /// </summary>
        private const int SectorBytes = 512;

        /// <summary>
        /// Stores the known SCSI signature entries used by this component.
        /// </summary>
        private static readonly byte[] ScsiSignature = Encoding.ASCII.GetBytes("SCSIDISK");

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

            // Port-level miniport commands can recover ATA identity and SMART pages hidden behind a RAID/SCSI disk interface.
            if (TryIdentify(ioControl, handle, device, out var identifyData))
            {
                StandardAtaProbe.ApplyAtaIdentify(device, identifyData);

                device.AlternateDevicePath = scsiPortPath;
                changed                    = true;
            }

            byte[] smartData       = null;
            byte[] smartThresholds = null;

            bool smartOk =
                (TryReadSmart(ioControl, handle, device, IoControlCodes.IOCTL_SCSI_MINIPORT_READ_SMART_ATTRIBS, out smartData)
              && TryReadSmart(ioControl, handle, device, IoControlCodes.IOCTL_SCSI_MINIPORT_READ_SMART_THRESHOLDS, out smartThresholds));

            if (!smartOk)
            {
                if (TryEnableSmart(ioControl, handle, device))
                {
                    smartOk =
                        (TryReadSmart(ioControl, handle, device, IoControlCodes.IOCTL_SCSI_MINIPORT_READ_SMART_ATTRIBS, out smartData)
                      && TryReadSmart(ioControl, handle, device, IoControlCodes.IOCTL_SCSI_MINIPORT_READ_SMART_THRESHOLDS, out smartThresholds));
                }
            }

            if (smartOk)
            {
                device.SupportsSmart       = true;
                device.SmartAttributes     = SmartProbe.ParseSmartPages(smartData, smartThresholds);
                device.AlternateDevicePath = scsiPortPath;
                changed                    = true;
            }

            if (changed && string.IsNullOrWhiteSpace(device.Controller.Kind))
            {
                device.Controller.Kind = ControllerKindNames.ScsiMiniport;
            }

            return changed;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentify(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, out byte[] identifyData)
        {
            var srb = CreateSrb(IoControlCodes.IOCTL_SCSI_MINIPORT_IDENTIFY, Marshal.SizeOf<SENDCMDOUTPARAMS>() + SectorBytes);

            var input = SENDCMDINPARAMS.CreateDefault();

            input.irDriveRegs.bCommandReg = AtaProtocolConstants.IdentifyDeviceCommand;
            input.bDriveNumber            = device.Scsi.TargetID.HasValue ? device.Scsi.TargetID.Value : (byte)0;

            return ExecuteMiniport(ioControl, handle, srb, input, out identifyData);
        }

        /// <summary>
        /// Attempts to read SMART.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="controlCode">The control code used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmart(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device, uint controlCode, out byte[] data)
        {
            var srb = CreateSrb(controlCode, Marshal.SizeOf<SENDCMDOUTPARAMS>() + SectorBytes);

            var input = SENDCMDINPARAMS.CreateDefault();

            input.irDriveRegs.bFeaturesReg     = controlCode == IoControlCodes.IOCTL_SCSI_MINIPORT_READ_SMART_THRESHOLDS ? SmartReadThresholdSubcommand : SmartReadDataSubcommand;
            input.irDriveRegs.bSectorCountReg  = 1;
            input.irDriveRegs.bSectorNumberReg = 1;
            input.irDriveRegs.bCylLowReg       = SmartCylinderLow;
            input.irDriveRegs.bCylHighReg      = SmartCylinderHigh;
            input.irDriveRegs.bCommandReg      = SmartCommand;
            input.bDriveNumber                 = device.Scsi.TargetID.HasValue ? device.Scsi.TargetID.Value : (byte)0;

            return ExecuteMiniport(ioControl, handle, srb, input, out data);
        }

        /// <summary>
        /// Attempts to enable SMART.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableSmart(IStorageIoControl ioControl, SafeFileHandle handle, StorageDevice device)
        {
            var srb = CreateSrb(IoControlCodes.IOCTL_SCSI_MINIPORT_ENABLE_SMART, Marshal.SizeOf<SENDCMDOUTPARAMS>());

            var input = SENDCMDINPARAMS.CreateDefault();

            input.irDriveRegs.bFeaturesReg     = SmartEnableOperationsSubcommand;
            input.irDriveRegs.bSectorCountReg  = 1;
            input.irDriveRegs.bSectorNumberReg = 1;
            input.irDriveRegs.bCylLowReg       = SmartCylinderLow;
            input.irDriveRegs.bCylHighReg      = SmartCylinderHigh;
            input.irDriveRegs.bCommandReg      = SmartCommand;
            input.bDriveNumber                 = device.Scsi.TargetID.HasValue ? device.Scsi.TargetID.Value : (byte)0;

            return ExecuteMiniport(ioControl, handle, srb, input, out _);
        }

        /// <summary>
        /// Executes miniport.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="srb">The srb used by the operation.</param>
        /// <param name="input">The input used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ExecuteMiniport(IStorageIoControl ioControl, SafeFileHandle handle, SRB_IO_CONTROL srb, SENDCMDINPARAMS input, out byte[] data)
        {
            data = null;

            var srbBytes   = MarshalExtensions.GetBytes(srb);
            var inputBytes = MarshalExtensions.GetBytes(input);

            var buffer = new byte[Marshal.SizeOf<SRB_IO_CONTROL>() + Marshal.SizeOf<SENDCMDOUTPARAMS>() + SectorBytes];

            Buffer.BlockCopy(srbBytes  , 0, buffer, 0              , srbBytes.Length  );
            Buffer.BlockCopy(inputBytes, 0, buffer, srbBytes.Length, inputBytes.Length);

            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var outputOffset = Marshal.SizeOf<SRB_IO_CONTROL>();
            int dataOffset   = outputOffset + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

            if (dataOffset + SectorBytes > buffer.Length)
            {
                return false;
            }

            data = new byte[SectorBytes];

            Buffer.BlockCopy(buffer, dataOffset, data, 0, data.Length);

            return true;
        }

        /// <summary>
        /// Creates srb.
        /// </summary>
        /// <param name="controlCode">The control code used by the operation.</param>
        /// <param name="payloadLength">The payload length used by the operation.</param>
        /// <returns>A new srb instance.</returns>
        private static SRB_IO_CONTROL CreateSrb(uint controlCode, int payloadLength)
        {
            var srb = new SRB_IO_CONTROL();

            srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            srb.Signature    = new byte[8];

            Array.Copy(ScsiSignature, srb.Signature, Math.Min(ScsiSignature.Length, srb.Signature.Length));

            srb.Timeout     = 2;
            srb.ControlCode = controlCode;
            srb.Length      = (uint)payloadLength;

            return srb;
        }

        #endregion
    }
}
