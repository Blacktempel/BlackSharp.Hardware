// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Smart;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers SMART entries exposed by the system.
    /// </summary>
    public static class SmartProbe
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
        /// Defines the fixed SMART sector bytes value used by this component.
        /// </summary>
        private const int SmartSectorBytes = 512;

        /// <summary>
        /// Stores the known SCSI signature entries used by this component.
        /// </summary>
        private static readonly byte[] ScsiSignature = Encoding.ASCII.GetBytes("SCSIDISK");

        #endregion

        #region Public

        /// <summary>
        /// Attempts to populate SMART data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateSmartData(StorageDevice device, IStorageIoControl ioControl)
        {
            return TryPopulateSmartData(device, ioControl, false);
        }

        /// <summary>
        /// Attempts to refresh SMART data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryRefreshSmartData(StorageDevice device, IStorageIoControl ioControl)
        {
            return TryPopulateSmartData(device, ioControl, true);
        }

        /// <summary>
        /// Parses SMART pages.
        /// </summary>
        /// <param name="dataPage">The data page used by the operation.</param>
        /// <param name="thresholdPage">The threshold page used by the operation.</param>
        /// <returns>The parsed SMART pages entries.</returns>
        public static List<SmartAttributeEntry> ParseSmartPages(byte[] dataPage, byte[] thresholdPage)
        {
            return ParseSmartPages(dataPage, thresholdPage, null);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Parses SMART pages.
        /// </summary>
        /// <param name="dataPage">The data page used by the operation.</param>
        /// <param name="thresholdPage">The threshold page used by the operation.</param>
        /// <param name="cachedThresholds">The cached thresholds used by the operation.</param>
        /// <returns>The parsed SMART pages entries.</returns>
        internal static List<SmartAttributeEntry> ParseSmartPages(byte[] dataPage, byte[] thresholdPage, IDictionary<byte, byte> cachedThresholds)
        {
            // Parse the data and threshold pages together so raw attributes can be annotated with their matching failure limits.
            var result = new List<SmartAttributeEntry>();

            var thresholds = ParseThresholds(thresholdPage, cachedThresholds);

            if (dataPage == null || dataPage.Length < 362)
            {
                return result;
            }

            // Decode every populated 12-byte SMART attribute record from the ATA data page.
            for (int offset = 2; offset + 12 <= 362; offset += 12)
            {
                byte id = dataPage[offset];

                if (id == 0)
                {
                    continue;
                }

                var entry = new SmartAttributeEntry();

                entry.ID           = id;
                entry.StatusFlags  = dataPage.ToUInt16LittleEndian(offset + 1);
                entry.CurrentValue = dataPage[offset + 3];
                entry.WorstValue   = dataPage[offset + 4];
                entry.RawValue     = dataPage.ToUInt48LittleEndian(offset + 5);

                if (thresholds.TryGetValue(id, out var threshold))
                {
                    entry.ThresholdValue = threshold;
                }

                result.Add(entry);
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to populate SMART data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="refreshOnly">The refresh only used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryPopulateSmartData(StorageDevice device, IStorageIoControl ioControl, bool refreshOnly)
        {
            if (device?.ProbePlan?.IsDeferred(StorageProbeOperation.AtaSmart) == true)
            {
                return false;
            }

            return StorageProbeDeviceAccess.TryPopulateDevice(device, ioControl, refreshOnly, TryPopulateSmartDataFromHandle);
        }

        /// <summary>
        /// Attempts to populate SMART data from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="refreshOnly">The refresh only used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryPopulateSmartDataFromHandle(
            StorageDevice device,
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            bool refreshOnly)
        {
            byte[] smartData       = null;
            byte[] smartThresholds = null;

            var succeededPath = SmartProbeReadPath.Unknown;
            var cachedPath = device.ProbePlan != null
                ? device.ProbePlan.AtaSmartReadPath
                : SmartProbeReadPath.Unknown;

            // Refreshes reuse the proven command path; initial discovery falls through the supported ATA SMART transports.
            bool readThresholds = !refreshOnly;

            bool ok = refreshOnly
                   && cachedPath != SmartProbeReadPath.Unknown
                   && TryReadSmartPagesViaPath(
                    ioControl,
                    handle,
                    cachedPath,
                    readThresholds,
                    out smartData,
                    out smartThresholds);

            if (ok)
            {
                succeededPath = cachedPath;
            }
            else if (refreshOnly && cachedPath == SmartProbeReadPath.Unknown)
            {
                ok = TryReadSmartPagesViaAnyPath(
                    ioControl,
                    handle,
                    readThresholds,
                    out smartData,
                    out smartThresholds,
                    out succeededPath);
            }
            else if (!refreshOnly)
            {
                ok = TryReadSmartPagesViaAnyPath(
                    ioControl,
                    handle,
                    readThresholds,
                    out smartData,
                    out smartThresholds,
                    out succeededPath);

                if (!ok)
                {
                    TryEnableSmartViaAtaPassThrough(ioControl, handle);

                    TryEnableSmartViaIdePassThrough(ioControl, handle);

                    TryEnableSmartViaDfp(ioControl, handle);

                    TryEnableSmartViaScsiMiniport(ioControl, handle);

                    ok = TryReadSmartPagesViaAnyPath(
                        ioControl,
                        handle,
                        readThresholds,
                        out smartData,
                        out smartThresholds,
                        out succeededPath);
                }
            }

            // Try kernel SMART reads when the preceding transports have failed.
            if (!ok && !StorageProbeIoScope.ShouldStop(ioControl) && ioControl is WindowsStorageIoControl windowsIO
             && TryReadSmartPagesViaDriver(windowsIO, device, readThresholds, out smartData, out smartThresholds))
            {
                ok = true;
                succeededPath = SmartProbeReadPath.DriverScsi;
            }

            if (!ok)
            {
                return false;
            }

            var cachedThresholds = device.ProbePlan != null
                ? device.ProbePlan.CachedSmartThresholds
                : null;

            var attributes = ParseSmartPages(smartData, smartThresholds, cachedThresholds);

            if (attributes.Count == 0)
            {
                return false;
            }

            device.SupportsSmart   = true;
            device.SmartAttributes = attributes;

            if (device.ProbePlan != null)
            {
                if (succeededPath != SmartProbeReadPath.Unknown)
                {
                    device.ProbePlan.AtaSmartReadPath = succeededPath;
                }

                if (!refreshOnly)
                {
                    device.ProbePlan.RecordSmartThresholds(attributes);
                }
            }

            return true;
        }

        /// <summary>
        /// Attempts to read SMART pages VIA any path.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="readThresholds">The read thresholds used by the operation.</param>
        /// <param name="smartData">When this method returns, contains the SMART data result.</param>
        /// <param name="smartThresholds">When this method returns, contains the SMART thresholds result.</param>
        /// <param name="succeededPath">When this method returns, contains the succeeded path result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartPagesViaAnyPath(IStorageIoControl ioControl, SafeFileHandle handle, bool readThresholds, out byte[] smartData, out byte[] smartThresholds, out SmartProbeReadPath succeededPath)
        {
            // Prefer modern direct ATA pass-through, then fall back through progressively older Windows contracts. Stop
            // at the first complete data/threshold pair so the cached path is deterministic on later refreshes.
            if (TryReadSmartPagesViaPath(ioControl, handle, SmartProbeReadPath.AtaPassThrough, readThresholds, out smartData, out smartThresholds))
            {
                succeededPath = SmartProbeReadPath.AtaPassThrough;

                return true;
            }

            if (TryReadSmartPagesViaPath(ioControl, handle, SmartProbeReadPath.IdePassThrough, readThresholds, out smartData, out smartThresholds))
            {
                succeededPath = SmartProbeReadPath.IdePassThrough;

                return true;
            }

            if (TryReadSmartPagesViaPath(ioControl, handle, SmartProbeReadPath.Dfp, readThresholds, out smartData, out smartThresholds))
            {
                succeededPath = SmartProbeReadPath.Dfp;

                return true;
            }

            if (TryReadSmartPagesViaPath(ioControl, handle, SmartProbeReadPath.ScsiMiniport, readThresholds, out smartData, out smartThresholds))
            {
                succeededPath = SmartProbeReadPath.ScsiMiniport;

                return true;
            }

            succeededPath   = SmartProbeReadPath.Unknown;
            smartData       = null;
            smartThresholds = null;

            return false;
        }

        /// <summary>
        /// Attempts to read SMART attributes and optional thresholds through the configured driver.
        /// </summary>
        /// <param name="ioControl">The Windows storage backend used for kernel SMART requests.</param>
        /// <param name="device">The storage device to read.</param>
        /// <param name="readThresholds">Whether to read the SMART threshold page.</param>
        /// <param name="smartData">Receives the SMART attribute page.</param>
        /// <param name="smartThresholds">Receives the SMART threshold page.</param>
        /// <returns><see langword="true"/> when all requested pages were read.</returns>
        private static bool TryReadSmartPagesViaDriver(WindowsStorageIoControl ioControl, StorageDevice device, bool readThresholds,
            out byte[] smartData, out byte[] smartThresholds)
        {
            smartData = null;
            smartThresholds = null;

            if (ioControl.KernelDriver == null || device == null || !device.StorageDeviceNumber.HasValue
             || device.IsUsbConnected
             || device.TransportKind == StorageTransportKind.Usb
             || device.TransportKind == StorageTransportKind.Nvme
             || device.TransportKind == StorageTransportKind.Sd
             || device.TransportKind == StorageTransportKind.Mmc
             || device.TransportKind == StorageTransportKind.Virtual)
            {
                return false;
            }

            try
            {
                return ioControl.TryReadKernelSmartPage(device.StorageDeviceNumber.Value, SmartReadDataSubcommand, out smartData)
                    && (!readThresholds
                     || ioControl.TryReadKernelSmartPage(device.StorageDeviceNumber.Value, SmartReadThresholdSubcommand, out smartThresholds));
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read SMART pages VIA path.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="readThresholds">The read thresholds used by the operation.</param>
        /// <param name="smartData">When this method returns, contains the SMART data result.</param>
        /// <param name="smartThresholds">When this method returns, contains the SMART thresholds result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartPagesViaPath(IStorageIoControl ioControl, SafeFileHandle handle, SmartProbeReadPath path, bool readThresholds, out byte[] smartData, out byte[] smartThresholds)
        {
            smartData       = null;
            smartThresholds = null;

            // During a full probe, a path counts as successful only when the optional threshold page also succeeds.
            // Refresh-only calls omit thresholds and therefore require only the volatile SMART data page.
            switch (path)
            {
                case SmartProbeReadPath.AtaPassThrough:
                    return TryReadSmartViaAtaPassThrough(ioControl, handle, SmartReadDataSubcommand, out smartData)
                        && (!readThresholds || TryReadSmartViaAtaPassThrough(ioControl, handle, SmartReadThresholdSubcommand, out smartThresholds));
                case SmartProbeReadPath.IdePassThrough:
                    return TryReadSmartViaIdePassThrough(ioControl, handle, SmartReadDataSubcommand, out smartData)
                        && (!readThresholds || TryReadSmartViaIdePassThrough(ioControl, handle, SmartReadThresholdSubcommand, out smartThresholds));
                case SmartProbeReadPath.Dfp:
                    return TryReadSmartViaDfp(ioControl, handle, SmartReadDataSubcommand, out smartData)
                        && (!readThresholds || TryReadSmartViaDfp(ioControl, handle, SmartReadThresholdSubcommand, out smartThresholds));
                case SmartProbeReadPath.ScsiMiniport:
                    return TryReadSmartViaScsiMiniport(ioControl, handle, IoControlCodes.IOCTL_SCSI_MINIPORT_READ_SMART_ATTRIBS, out smartData)
                        && (!readThresholds || TryReadSmartViaScsiMiniport(ioControl, handle, IoControlCodes.IOCTL_SCSI_MINIPORT_READ_SMART_THRESHOLDS, out smartThresholds));
                default:
                    return false;
            }
        }

        /// <summary>
        /// Attempts to read SMART VIA ATA pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="feature">The feature used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartViaAtaPassThrough(IStorageIoControl ioControl, SafeFileHandle handle, byte feature, out byte[] data)
        {
            return TryReadSmartViaAtaOrIdePassThrough(ioControl, handle, feature, false, out data);
        }

        /// <summary>
        /// Attempts to read SMART VIA ATA or ide pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="feature">The feature used by the operation.</param>
        /// <param name="useIdePassThrough">The use ide pass through used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartViaAtaOrIdePassThrough(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            byte feature,
            bool useIdePassThrough,
            out byte[] data)
        {
            // Issue SMART READ DATA through ATA pass-through and require the complete attribute sector.
            data = null;

            var request = ATA_PASS_THROUGH_EX_WITH_BUFFERS.CreateDefault();

            request.Apt.Length                           = (ushort)Marshal.SizeOf<ATA_PASS_THROUGH_EX>();
            request.Apt.TimeOutValue                     = 2;
            request.Apt.AtaFlags                         = 0x02;
            request.Apt.DataTransferLength               = SmartSectorBytes;
            request.Apt.DataBufferOffset                 = (ulong)Marshal.OffsetOf<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(nameof(ATA_PASS_THROUGH_EX_WITH_BUFFERS.Buf)).ToInt64();
            request.Apt.CurrentTaskFile.bFeaturesReg     = feature;
            request.Apt.CurrentTaskFile.bSectorCountReg  = 1;
            request.Apt.CurrentTaskFile.bSectorNumberReg = 1;
            request.Apt.CurrentTaskFile.bCylLowReg       = SmartCylinderLow;
            request.Apt.CurrentTaskFile.bCylHighReg      = SmartCylinderHigh;
            request.Apt.CurrentTaskFile.bCommandReg      = SmartCommand;
            request.Apt.CurrentTaskFile.bDriveHeadReg    = 0xA0;

            var buffer = MarshalExtensions.GetBytes(request);

            bool success = useIdePassThrough
                ? ioControl.TryIdePassThrough(handle, buffer, buffer, out _)
                : ioControl.TryAtaPassThrough(handle, buffer, buffer, out _);

            if (!success)
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(buffer);

            data = new byte[SmartSectorBytes];

            Buffer.BlockCopy(response.Buf, 0, data, 0, data.Length);

            return true;
        }

        /// <summary>
        /// Attempts to read SMART VIA ide pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="feature">The feature used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartViaIdePassThrough(IStorageIoControl ioControl, SafeFileHandle handle, byte feature, out byte[] data)
        {
            return TryReadSmartViaAtaOrIdePassThrough(ioControl, handle, feature, true, out data);
        }

        /// <summary>
        /// Attempts to read SMART VIA dfp.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="feature">The feature used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartViaDfp(IStorageIoControl ioControl, SafeFileHandle handle, byte feature, out byte[] data)
        {
            // SMART_RCV_DRIVE_DATA uses a variable-length SENDCMDOUTPARAMS structure whose final byte is the first byte
            // of the returned 512-byte sector.
            data = null;

            var input = SENDCMDINPARAMS.CreateDefault();

            input.cBufferSize                  = SmartSectorBytes;
            input.irDriveRegs.bFeaturesReg     = feature;
            input.irDriveRegs.bSectorCountReg  = 1;
            input.irDriveRegs.bSectorNumberReg = 1;
            input.irDriveRegs.bCylLowReg       = SmartCylinderLow;
            input.irDriveRegs.bCylHighReg      = SmartCylinderHigh;
            input.irDriveRegs.bCommandReg      = SmartCommand;
            input.irDriveRegs.bDriveHeadReg    = 0xA0;

            var inputBuffer  = MarshalExtensions.GetBytes(input);
            var outputBuffer = new byte[Marshal.SizeOf<SENDCMDOUTPARAMS>() + SmartSectorBytes - 1];

            if (!ioControl.TrySmartReceiveDriveData(handle, inputBuffer, outputBuffer, out var bytesReturned))
            {
                return false;
            }

            int dataOffset = Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

            // Keep the offset check even though the local buffer is sized for the expected structure; native wrappers
            // may replace or truncate the response buffer in alternate implementations.
            if (dataOffset + SmartSectorBytes > outputBuffer.Length)
            {
                return false;
            }

            data = new byte[SmartSectorBytes];

            Buffer.BlockCopy(outputBuffer, dataOffset, data, 0, data.Length);

            return true;
        }

        /// <summary>
        /// Attempts to read SMART VIA SCSI miniport.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="controlCode">The control code used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartViaScsiMiniport(IStorageIoControl ioControl, SafeFileHandle handle, uint controlCode, out byte[] data)
        {
            // Encode the drive index in the legacy miniport header before requesting its SMART page.
            data = null;

            if (!ioControl.TryGetScsiAddress(handle, out var scsiAddress))
            {
                return false;
            }

            // The miniport contract wraps ATA task-file registers behind an SRB_IO_CONTROL header.
            var srb = new SRB_IO_CONTROL();

            srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            srb.Signature    = new byte[8];

            Array.Copy(ScsiSignature, srb.Signature, Math.Min(ScsiSignature.Length, srb.Signature.Length));

            srb.Timeout     = 2;
            srb.ControlCode = controlCode;
            srb.Length      = (uint)(Marshal.SizeOf<SENDCMDOUTPARAMS>() + SmartSectorBytes);

            var input = SENDCMDINPARAMS.CreateDefault();

            input.irDriveRegs.bCommandReg = SmartCommand;
            input.bDriveNumber            = scsiAddress.TargetID;

            var srbBytes   = MarshalExtensions.GetBytes(srb);
            var inputBytes = MarshalExtensions.GetBytes(input);

            var buffer = new byte[Marshal.SizeOf<SRB_IO_CONTROL>() + Marshal.SizeOf<SENDCMDOUTPARAMS>() + SmartSectorBytes];

            Buffer.BlockCopy(srbBytes  , 0, buffer, 0              , srbBytes.Length  );
            Buffer.BlockCopy(inputBytes, 0, buffer, srbBytes.Length, inputBytes.Length);

            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var outputOffset = Marshal.SizeOf<SRB_IO_CONTROL>();
            int dataOffset   = outputOffset + Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

            if (dataOffset + SmartSectorBytes > buffer.Length)
            {
                return false;
            }

            data = new byte[SmartSectorBytes];

            Buffer.BlockCopy(buffer, dataOffset, data, 0, data.Length);

            return true;
        }

        /// <summary>
        /// Attempts to enable SMART VIA ATA pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableSmartViaAtaPassThrough(IStorageIoControl ioControl, SafeFileHandle handle)
        {
            return TryEnableSmartViaAtaOrIdePassThrough(ioControl, handle, false);
        }

        /// <summary>
        /// Attempts to enable SMART VIA ATA or ide pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="useIdePassThrough">The use ide pass through used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableSmartViaAtaOrIdePassThrough(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            bool useIdePassThrough)
        {
            // SMART enable is a non-data ATA command. The legacy IDE wrapper still expects the embedded buffer offset,
            // whereas ATA_PASS_THROUGH accepts zero when no transfer is requested.
            var request = ATA_PASS_THROUGH_EX_WITH_BUFFERS.CreateDefault();

            request.Apt.Length             = (ushort)Marshal.SizeOf<ATA_PASS_THROUGH_EX>();
            request.Apt.TimeOutValue       = 2;
            request.Apt.AtaFlags           = 0;
            request.Apt.DataTransferLength = 0;
            request.Apt.DataBufferOffset = useIdePassThrough
                ? (ulong)Marshal.OffsetOf<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(nameof(ATA_PASS_THROUGH_EX_WITH_BUFFERS.Buf)).ToInt64()
                : 0;
            request.Apt.CurrentTaskFile.bFeaturesReg     = SmartEnableOperationsSubcommand;
            request.Apt.CurrentTaskFile.bSectorCountReg  = 1;
            request.Apt.CurrentTaskFile.bSectorNumberReg = 1;
            request.Apt.CurrentTaskFile.bCylLowReg       = SmartCylinderLow;
            request.Apt.CurrentTaskFile.bCylHighReg      = SmartCylinderHigh;
            request.Apt.CurrentTaskFile.bCommandReg      = SmartCommand;
            request.Apt.CurrentTaskFile.bDriveHeadReg    = 0xA0;

            var buffer = MarshalExtensions.GetBytes(request);

            return useIdePassThrough
                 ? ioControl.TryIdePassThrough(handle, buffer, buffer, out _)
                 : ioControl.TryAtaPassThrough(handle, buffer, buffer, out _);
        }

        /// <summary>
        /// Attempts to enable SMART VIA ide pass through.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableSmartViaIdePassThrough(IStorageIoControl ioControl, SafeFileHandle handle)
        {
            return TryEnableSmartViaAtaOrIdePassThrough(ioControl, handle, true);
        }

        /// <summary>
        /// Attempts to enable SMART VIA dfp.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableSmartViaDfp(IStorageIoControl ioControl, SafeFileHandle handle)
        {
            var input = SENDCMDINPARAMS.CreateDefault();

            input.cBufferSize                  = 0;
            input.irDriveRegs.bFeaturesReg     = SmartEnableOperationsSubcommand;
            input.irDriveRegs.bSectorCountReg  = 1;
            input.irDriveRegs.bSectorNumberReg = 1;
            input.irDriveRegs.bCylLowReg       = SmartCylinderLow;
            input.irDriveRegs.bCylHighReg      = SmartCylinderHigh;
            input.irDriveRegs.bCommandReg      = SmartCommand;
            input.irDriveRegs.bDriveHeadReg    = 0xA0;

            var inputBuffer  = MarshalExtensions.GetBytes(input);
            var outputBuffer = new byte[Marshal.SizeOf<SENDCMDOUTPARAMS>()];

            return ioControl.TrySmartSendDriveCommand(handle, inputBuffer, outputBuffer, out var bytesReturned);
        }

        /// <summary>
        /// Attempts to enable SMART VIA SCSI miniport.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableSmartViaScsiMiniport(IStorageIoControl ioControl, SafeFileHandle handle)
        {
            if (!ioControl.TryGetScsiAddress(handle, out var scsiAddress))
            {
                return false;
            }

            var srb = new SRB_IO_CONTROL();

            srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            srb.Signature    = new byte[8];

            Array.Copy(ScsiSignature, srb.Signature, Math.Min(ScsiSignature.Length, srb.Signature.Length));

            srb.Timeout     = 2;
            srb.ControlCode = IoControlCodes.IOCTL_SCSI_MINIPORT_ENABLE_SMART;
            srb.Length      = (uint)Marshal.SizeOf<SENDCMDINPARAMS>();

            var input = SENDCMDINPARAMS.CreateDefault();

            input.irDriveRegs.bFeaturesReg     = SmartEnableOperationsSubcommand;
            input.irDriveRegs.bSectorCountReg  = 1;
            input.irDriveRegs.bSectorNumberReg = 1;
            input.irDriveRegs.bCylLowReg       = SmartCylinderLow;
            input.irDriveRegs.bCylHighReg      = SmartCylinderHigh;
            input.irDriveRegs.bCommandReg      = SmartCommand;

            // Address the physical target reported for this handle, not its Windows disk number.
            input.bDriveNumber                 = scsiAddress.TargetID;

            var srbBytes   = MarshalExtensions.GetBytes(srb);
            var inputBytes = MarshalExtensions.GetBytes(input);

            // Miniports expect the header and SENDCMDINPARAMS payload in one contiguous in/out buffer.
            var buffer = new byte[Marshal.SizeOf<SRB_IO_CONTROL>() + inputBytes.Length];

            Buffer.BlockCopy(srbBytes  , 0, buffer, 0              , srbBytes.Length  );
            Buffer.BlockCopy(inputBytes, 0, buffer, srbBytes.Length, inputBytes.Length);

            return ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned);
        }

        /// <summary>
        /// Parses thresholds.
        /// </summary>
        /// <param name="thresholdPage">The threshold page used by the operation.</param>
        /// <param name="cachedThresholds">The cached thresholds used by the operation.</param>
        /// <returns>The parsed thresholds value.</returns>
        private static Dictionary<byte, byte> ParseThresholds(byte[] thresholdPage, IDictionary<byte, byte> cachedThresholds)
        {
            var result = cachedThresholds != null
                ? new Dictionary<byte, byte>(cachedThresholds)
                : new Dictionary<byte, byte>();

            if (thresholdPage == null || thresholdPage.Length < 362)
            {
                return result;
            }

            // Index every populated SMART threshold record by its attribute identifier.
            for (int offset = 2; offset + 12 <= 362; offset += 12)
            {
                byte id = thresholdPage[offset];

                if (id == 0)
                {
                    continue;
                }

                result[id] = thresholdPage[offset + 1];
            }

            return result;
        }

        #endregion
    }
}
