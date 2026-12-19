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
    /// Discovers SCSI sat entries exposed by the system.
    /// </summary>
    public static class ScsiSatProbe
    {
        #region Fields

        /// <summary>
        /// Defines the fixed SMART enable command value used by this component.
        /// </summary>
        private const byte SmartEnableCommand = 0xD8;

        /// <summary>
        /// Identifies a SCSI request without data transfer.
        /// </summary>
        private const byte ScsiDataUnspecified = 2;

        /// <summary>
        /// Identifies successful completion of a SCSI command.
        /// </summary>
        private const byte ScsiStatusGood = 0;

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
        /// Defines the fixed SMART cylinder low value used by this component.
        /// </summary>
        private const byte SmartCylinderLow = 0x4F;

        /// <summary>
        /// Defines the fixed SMART cylinder high value used by this component.
        /// </summary>
        private const byte SmartCylinderHigh = 0xC2;

        /// <summary>
        /// Defines the expected size of data length.
        /// </summary>
        private const int DataLength = 512;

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

            var flavor = GetFlavor(device);

            if (!TryIdentify(ioControl, device.DevicePath, 0xA0, flavor, out var identifyData)
             && !TryIdentify(ioControl, device.DevicePath, 0xB0, flavor, out identifyData))
            {
                //Fallback: try generic SAT
                if (!TryIdentify(ioControl, device.DevicePath, 0xA0, SatPassThroughFlavor.GenericSat, out identifyData)
                 && !TryIdentify(ioControl, device.DevicePath, 0xB0, SatPassThroughFlavor.GenericSat, out identifyData))
                {
                    return false;
                }
            }

            StandardAtaProbe.ApplyAtaIdentify(device, identifyData);

            return true;
        }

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
        /// Attempts to populate identify data from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateIdentifyDataFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle)
        {
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            var flavor = GetFlavor(device);

            if (!TryIdentifyOnHandle(ioControl, handle, 0xA0, flavor, out var identifyData)
             && !TryIdentifyOnHandle(ioControl, handle, 0xB0, flavor, out identifyData))
            {
                //Fallback: try generic SAT
                if (!TryIdentifyOnHandle(ioControl, handle, 0xA0, SatPassThroughFlavor.GenericSat, out identifyData)
                 && !TryIdentifyOnHandle(ioControl, handle, 0xB0, SatPassThroughFlavor.GenericSat, out identifyData))
                {
                    return false;
                }
            }

            StandardAtaProbe.ApplyAtaIdentify(device, identifyData);

            return true;
        }

        /// <summary>
        /// Attempts to populate SMART data from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateSmartDataFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle)
        {
            return TryPopulateSmartDataFromHandle(device, ioControl, handle, false);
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
            if (device?.ProbePlan?.IsDeferred(StorageProbeOperation.ScsiSatSmart) == true)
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
        private static bool TryPopulateSmartDataFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle, bool refreshOnly)
        {
            if (device == null || ioControl == null || handle == null || handle.IsInvalid
             || device.ProbePlan?.IsDeferred(StorageProbeOperation.ScsiSatSmart) == true)
            {
                return false;
            }

            var flavor = GetFlavor(device);

            // A cached bridge target is tried first during refresh; discovery may probe alternate SAT encodings and target bytes.
            bool readThresholds = !refreshOnly;

            byte[] smartData       = null;
            byte[] smartThresholds = null;

            byte succeededTarget = 0;
            var  succeededFlavor = flavor;

            bool ok = false;

            if (refreshOnly && device.ProbePlan != null && device.ProbePlan.SatSmartFlavor.HasValue && device.ProbePlan.SatSmartTarget.HasValue)
            {
                succeededFlavor = device.ProbePlan.SatSmartFlavor.Value;
                succeededTarget = device.ProbePlan.SatSmartTarget.Value;

                ok = TrySmartReadPagesOnHandle(ioControl, handle, succeededTarget, succeededFlavor, readThresholds, out smartData, out smartThresholds);
            }
            else if (refreshOnly)
            {
                ok = TrySmartReadPagesOnHandle(ioControl, handle, 0xA0, flavor, readThresholds, out smartData, out smartThresholds);

                if (ok)
                {
                    succeededTarget = 0xA0;
                    succeededFlavor = flavor;
                }
                else if (TrySmartReadPagesOnHandle(ioControl, handle, 0xB0, flavor, readThresholds, out smartData, out smartThresholds))
                {
                    ok = true;

                    succeededTarget = 0xB0;
                    succeededFlavor = flavor;
                }
                else if (TrySmartReadPagesOnHandle(ioControl, handle, 0xA0, SatPassThroughFlavor.GenericSat, readThresholds, out smartData, out smartThresholds))
                {
                    ok = true;

                    succeededTarget = 0xA0;
                    succeededFlavor = SatPassThroughFlavor.GenericSat;
                }
                else if (TrySmartReadPagesOnHandle(ioControl, handle, 0xB0, SatPassThroughFlavor.GenericSat, readThresholds, out smartData, out smartThresholds))
                {
                    ok = true;

                    succeededTarget = 0xB0;
                    succeededFlavor = SatPassThroughFlavor.GenericSat;
                }
            }
            else if (!refreshOnly)
            {
                ok = TrySmartReadPagesOnHandle(ioControl, handle, 0xA0, flavor, readThresholds, out smartData, out smartThresholds);

                if (ok)
                {
                    succeededTarget = 0xA0;
                    succeededFlavor = flavor;
                }
                else if (TrySmartReadPagesOnHandle(ioControl, handle, 0xB0, flavor, readThresholds, out smartData, out smartThresholds))
                {
                    ok = true;

                    succeededTarget = 0xB0;
                    succeededFlavor = flavor;
                }
                else if (TrySmartReadPagesOnHandle(ioControl, handle, 0xA0, SatPassThroughFlavor.GenericSat, readThresholds, out smartData, out smartThresholds))
                {
                    ok = true;

                    succeededTarget = 0xA0;
                    succeededFlavor = SatPassThroughFlavor.GenericSat;
                }
                else if (TrySmartReadPagesOnHandle(ioControl, handle, 0xB0, SatPassThroughFlavor.GenericSat, readThresholds, out smartData, out smartThresholds))
                {
                    ok = true;

                    succeededTarget = 0xB0;
                    succeededFlavor = SatPassThroughFlavor.GenericSat;
                }

                if (!ok)
                {
                    ok = TryEnableAndReadSmartPagesOnHandle(ioControl, handle, 0xA0, flavor, readThresholds, out smartData, out smartThresholds);

                    if (ok)
                    {
                        succeededTarget = 0xA0;
                        succeededFlavor = flavor;
                    }
                    else if (TryEnableAndReadSmartPagesOnHandle(ioControl, handle, 0xB0, flavor, readThresholds, out smartData, out smartThresholds))
                    {
                        ok = true;

                        succeededTarget = 0xB0;
                        succeededFlavor = flavor;
                    }
                    else if (TryEnableAndReadSmartPagesOnHandle(ioControl, handle, 0xA0, SatPassThroughFlavor.GenericSat, readThresholds, out smartData, out smartThresholds))
                    {
                        ok = true;

                        succeededTarget = 0xA0;
                        succeededFlavor = SatPassThroughFlavor.GenericSat;
                    }
                    else if (TryEnableAndReadSmartPagesOnHandle(ioControl, handle, 0xB0, SatPassThroughFlavor.GenericSat, readThresholds, out smartData, out smartThresholds))
                    {
                        ok = true;

                        succeededTarget = 0xB0;
                        succeededFlavor = SatPassThroughFlavor.GenericSat;
                    }
                }
            }

            if (!ok)
            {
                return false;
            }

            var cachedThresholds = device.ProbePlan != null ? device.ProbePlan.CachedSmartThresholds : null;

            var attributes = SmartProbe.ParseSmartPages(smartData, smartThresholds, cachedThresholds);

            if (attributes == null || attributes.Count == 0)
            {
                return false;
            }

            device.SupportsSmart   = true;
            device.SmartAttributes = attributes;

            if (device.ProbePlan != null)
            {
                device.ProbePlan.SatSmartTarget = succeededTarget;
                device.ProbePlan.SatSmartFlavor = succeededFlavor;

                if (!refreshOnly)
                {
                    device.ProbePlan.RecordSmartThresholds(attributes);
                }
            }

            return true;
        }

        /// <summary>
        /// Attempts to SMART read pages on handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="flavor">The flavor used by the operation.</param>
        /// <param name="readThresholds">The read thresholds used by the operation.</param>
        /// <param name="smartData">When this method returns, contains the SMART data result.</param>
        /// <param name="smartThresholds">When this method returns, contains the SMART thresholds result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TrySmartReadPagesOnHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte target, SatPassThroughFlavor flavor, bool readThresholds, out byte[] smartData, out byte[] smartThresholds)
        {
            smartData       = null;
            smartThresholds = null;

            return TrySmartReadOnHandle(ioControl, handle, target, flavor, SmartReadDataSubcommand, out smartData)
                && (!readThresholds || TrySmartReadOnHandle(ioControl, handle, target, flavor, SmartReadThresholdSubcommand, out smartThresholds));
        }

        /// <summary>
        /// Attempts to enable and read SMART pages on handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="flavor">The flavor used by the operation.</param>
        /// <param name="readThresholds">The read thresholds used by the operation.</param>
        /// <param name="smartData">When this method returns, contains the SMART data result.</param>
        /// <param name="smartThresholds">When this method returns, contains the SMART thresholds result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableAndReadSmartPagesOnHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte target, SatPassThroughFlavor flavor, bool readThresholds, out byte[] smartData, out byte[] smartThresholds)
        {
            smartData       = null;
            smartThresholds = null;

            return TryEnableSmartOnHandle(ioControl, handle, target, flavor)
                && TrySmartReadPagesOnHandle(ioControl, handle, target, flavor, readThresholds, out smartData, out smartThresholds);
        }

        /// <summary>
        /// Attempts to identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="flavor">The flavor used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentify(IStorageIoControl ioControl, string devicePath, byte target, SatPassThroughFlavor flavor, out byte[] identifyData)
        {
            // Try the selected SAT flavor and require a plausible ATA identify sector before accepting the bridge response.
            identifyData = null;

            var handle = ioControl.OpenDevice(
                devicePath,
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
                var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();

                request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
                request.Spt.SenseInfoLength    = 24;
                request.Spt.DataIn             = 1;
                request.Spt.DataTransferLength = DataLength;
                request.Spt.TimeOutValue       = 2;
                request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt32();
                request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt32();

                BuildIdentifyCdb(ref request.Spt, target, flavor);

                var buffer = MarshalExtensions.GetBytes(request);

                if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
                {
                    return false;
                }

                var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);

                identifyData = new byte[DataLength];

                Buffer.BlockCopy(response.DataBuf, 0, identifyData, 0, identifyData.Length);

                return NvmeProbeUtil.HasAnyNonZeroByte(identifyData);
            }
        }

        /// <summary>
        /// Attempts to identify on handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="flavor">The flavor used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIdentifyOnHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte target, SatPassThroughFlavor flavor, out byte[] identifyData)
        {
            identifyData = null;

            var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();

            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.SenseInfoLength    = 24;
            request.Spt.DataIn             = 1;
            request.Spt.DataTransferLength = DataLength;
            request.Spt.TimeOutValue       = 2;
            request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt32();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt32();

            BuildIdentifyCdb(ref request.Spt, target, flavor);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);

            identifyData = new byte[DataLength];

            Buffer.BlockCopy(response.DataBuf, 0, identifyData, 0, identifyData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(identifyData);
        }

        /// <summary>
        /// Attempts to SMART read on handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="flavor">The flavor used by the operation.</param>
        /// <param name="feature">The feature used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TrySmartReadOnHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte target, SatPassThroughFlavor flavor, byte feature, out byte[] data)
        {
            data = null;

            var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();

            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.SenseInfoLength    = 24;
            request.Spt.DataIn             = 1;
            request.Spt.DataTransferLength = DataLength;
            request.Spt.TimeOutValue       = 2;
            request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt32();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt32();

            BuildSmartCdb(ref request.Spt, target, flavor, feature);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);

            data = new byte[DataLength];

            Buffer.BlockCopy(response.DataBuf, 0, data, 0, data.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(data);
        }

        /// <summary>
        /// Sends a SMART ENABLE OPERATIONS request to the drive.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="target">The ATA device register value.</param>
        /// <param name="flavor">The bridge's ATA pass-through layout.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryEnableSmartOnHandle(IStorageIoControl ioControl, SafeFileHandle handle, byte target, SatPassThroughFlavor flavor)
        {
            var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();

            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.SenseInfoLength    = 24;
            request.Spt.DataIn             = ScsiDataUnspecified;
            request.Spt.DataTransferLength = 0;
            request.Spt.TimeOutValue       = 2;
            request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt32();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt32();

            BuildSmartEnableCdb(ref request.Spt, target, SmartEnableCommand, flavor);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned)
             || bytesReturned < request.Spt.Length)
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);

            // The port can return a SCSI error status in a successful IOCTL response.
            return response.Spt.ScsiStatus == ScsiStatusGood;
        }

        /// <summary>
        /// Builds a SMART ENABLE OPERATIONS CDB with the bridge's enable-specific fields.
        /// </summary>
        /// <param name="spt">The pass-through header containing the CDB to fill.</param>
        /// <param name="target">The ATA device register value.</param>
        /// <param name="command">The ATA SMART subcommand byte.</param>
        /// <param name="flavor">The bridge's ATA pass-through layout.</param>
        private static void BuildSmartEnableCdb(ref SCSI_PASS_THROUGH spt, byte target, byte command, SatPassThroughFlavor flavor)
        {
            Array.Clear(spt.Cdb, 0, spt.Cdb.Length);

            switch (flavor)
            {
                case SatPassThroughFlavor.Asm1352R:
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (0xE << 1);
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = command;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = 0x01;
                    spt.Cdb[6] = SmartCylinderLow;
                    spt.Cdb[7] = SmartCylinderHigh;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = SmartCommand;
                    break;
                case SatPassThroughFlavor.Realtek9220DP:
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (3 << 1);
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = command;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = 0x01;
                    spt.Cdb[6] = SmartCylinderLow;
                    spt.Cdb[7] = SmartCylinderHigh;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = SmartCommand;
                    break;
                case SatPassThroughFlavor.Sunplus:
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xF8;
                    spt.Cdb[1] = 0;
                    spt.Cdb[2] = 0x22;
                    spt.Cdb[3] = 0x10;
                    spt.Cdb[4] = 0x01;
                    spt.Cdb[5] = command;
                    spt.Cdb[6] = 0x01;
                    spt.Cdb[7] = 0;
                    spt.Cdb[8] = SmartCylinderLow;
                    spt.Cdb[9] = SmartCylinderHigh;
                    spt.Cdb[10] = target;
                    spt.Cdb[11] = SmartCommand;
                    break;
                case SatPassThroughFlavor.IoData:
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xE3;
                    spt.Cdb[1] = 0;
                    spt.Cdb[2] = command;
                    spt.Cdb[3] = 0;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = SmartCylinderLow;
                    spt.Cdb[6] = SmartCylinderHigh;
                    spt.Cdb[7] = target;
                    spt.Cdb[8] = SmartCommand;
                    spt.Cdb[9] = 0;
                    spt.Cdb[10] = 0;
                    spt.Cdb[11] = 0;
                    break;
                case SatPassThroughFlavor.Logitech:
                    spt.CdbLength = 10;

                    spt.Cdb[0] = 0xE0;
                    spt.Cdb[1] = 0;
                    spt.Cdb[2] = command;
                    spt.Cdb[3] = 0;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = SmartCylinderLow;
                    spt.Cdb[6] = SmartCylinderHigh;
                    spt.Cdb[7] = target;
                    spt.Cdb[8] = SmartCommand;
                    spt.Cdb[9] = 0x4C;
                    break;
                case SatPassThroughFlavor.Prolific:
                    spt.CdbLength = 16;

                    spt.Cdb[0] = 0xD8;
                    spt.Cdb[1] = 0x15;
                    spt.Cdb[2] = 0;
                    spt.Cdb[3] = command;
                    spt.Cdb[4] = 0x06;
                    spt.Cdb[5] = 0x7B;
                    spt.Cdb[6] = 0;
                    spt.Cdb[7] = 0;
                    spt.Cdb[8] = 0x02;
                    spt.Cdb[9] = 0;
                    spt.Cdb[10] = 0x01;
                    spt.Cdb[11] = 0;
                    spt.Cdb[12] = SmartCylinderLow;
                    spt.Cdb[13] = SmartCylinderHigh;
                    spt.Cdb[14] = target;
                    spt.Cdb[15] = SmartCommand;
                    break;
                case SatPassThroughFlavor.JMicron:
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xDF;
                    spt.Cdb[1] = 0x10;
                    spt.Cdb[2] = 0;
                    spt.Cdb[3] = 0x02;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = command;
                    spt.Cdb[6] = 0x01;
                    spt.Cdb[7] = 0x01;
                    spt.Cdb[8] = SmartCylinderLow;
                    spt.Cdb[9] = SmartCylinderHigh;
                    spt.Cdb[10] = target;
                    spt.Cdb[11] = SmartCommand;
                    break;
                case SatPassThroughFlavor.Cypress:
                    spt.CdbLength = 16;

                    spt.Cdb[0] = 0x24;
                    spt.Cdb[1] = 0x24;
                    spt.Cdb[2] = 0;
                    spt.Cdb[3] = 0xBE;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = 0;
                    spt.Cdb[6] = command;
                    spt.Cdb[7] = 0;
                    spt.Cdb[8] = 0;
                    spt.Cdb[9] = SmartCylinderLow;
                    spt.Cdb[10] = SmartCylinderHigh;
                    spt.Cdb[11] = target;
                    spt.Cdb[12] = SmartCommand;
                    spt.Cdb[13] = 0;
                    spt.Cdb[14] = 0;
                    spt.Cdb[15] = 0;
                    break;
                case SatPassThroughFlavor.GenericSat:
                default:
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (4 << 1);
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = command;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = 1;
                    spt.Cdb[6] = SmartCylinderLow;
                    spt.Cdb[7] = SmartCylinderHigh;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = SmartCommand;
                    break;
            }
        }

        /// <summary>
        /// Retrieves flavor.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested flavor.</returns>
        private static SatPassThroughFlavor GetFlavor(StorageDevice device)
        {
            // Select the SAT command layout from bridge and inquiry data, preferring specific quirks over the generic transport.
            if (device?.Controller?.VendorID == null)
            {
                return SatPassThroughFlavor.GenericSat;
            }

            switch (device.Controller.VendorID.Value)
            {
                case VendorIDConstants.Asmedia:
                    return SatPassThroughFlavor.Asm1352R;
                case VendorIDConstants.Realtek:
                    return SatPassThroughFlavor.Realtek9220DP;
                case VendorIDConstants.Sunplus:
                    return SatPassThroughFlavor.Sunplus;
                case VendorIDConstants.IoData:
                    return SatPassThroughFlavor.IoData;
                case VendorIDConstants.Logitec:
                    return SatPassThroughFlavor.Logitech;
                case VendorIDConstants.Prolific:
                    return SatPassThroughFlavor.Prolific;
                case VendorIDConstants.JMicron:
                    return SatPassThroughFlavor.JMicron;
                case VendorIDConstants.Cypress:
                    return SatPassThroughFlavor.Cypress;
            }

            return SatPassThroughFlavor.GenericSat;
        }

        /// <summary>
        /// Builds identify cdb.
        /// </summary>
        /// <param name="spt">The spt used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="flavor">The flavor used by the operation.</param>
        private static void BuildIdentifyCdb(ref SCSI_PASS_THROUGH spt, byte target, SatPassThroughFlavor flavor)
        {
            Array.Clear(spt.Cdb, 0, spt.Cdb.Length);

            // USB-to-SATA bridges wrap ATA IDENTIFY in incompatible vendor CDB layouts; unused bytes must remain zero.
            switch (flavor)
            {
                case SatPassThroughFlavor.Asm1352R:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (0xE << 1) | 0;
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = 0;
                    spt.Cdb[4] = 0x01;
                    spt.Cdb[5] = 0;
                    spt.Cdb[6] = 0;
                    spt.Cdb[7] = 0;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = AtaProtocolConstants.IdentifyDeviceCommand;
                } break;
                case SatPassThroughFlavor.Realtek9220DP:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (4 << 1) | 0;
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = 0;
                    spt.Cdb[4] = 0x01;
                    spt.Cdb[5] = 0;
                    spt.Cdb[6] = 0;
                    spt.Cdb[7] = 0;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = AtaProtocolConstants.IdentifyDeviceCommand;
                } break;
                case SatPassThroughFlavor.Sunplus:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0]  = 0xF8;
                    spt.Cdb[1]  = 0;
                    spt.Cdb[2]  = 0x22;
                    spt.Cdb[3]  = 0x10;
                    spt.Cdb[4]  = 0x01;
                    spt.Cdb[5]  = 0;
                    spt.Cdb[6]  = 0x01;
                    spt.Cdb[7]  = 0;
                    spt.Cdb[8]  = 0;
                    spt.Cdb[9]  = 0;
                    spt.Cdb[10] = target;
                    spt.Cdb[11] = AtaProtocolConstants.IdentifyDeviceCommand;
                } break;
                case SatPassThroughFlavor.IoData:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0]  = 0xE3;
                    spt.Cdb[1]  = 0;
                    spt.Cdb[2]  = 0;
                    spt.Cdb[3]  = 0x01;
                    spt.Cdb[4]  = 0x01;
                    spt.Cdb[5]  = 0;
                    spt.Cdb[6]  = 0;
                    spt.Cdb[7]  = target;
                    spt.Cdb[8]  = AtaProtocolConstants.IdentifyDeviceCommand;
                    spt.Cdb[9]  = 0;
                    spt.Cdb[10] = 0;
                    spt.Cdb[11] = 0;
                } break;
                case SatPassThroughFlavor.Logitech:
                {
                    spt.CdbLength = 10;

                    spt.Cdb[0] = 0xE0;
                    spt.Cdb[1] = 0;
                    spt.Cdb[2] = 0;
                    spt.Cdb[3] = 0;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = 0;
                    spt.Cdb[6] = 0;
                    spt.Cdb[7] = target;
                    spt.Cdb[8] = AtaProtocolConstants.IdentifyDeviceCommand;
                    spt.Cdb[9] = 0x4C;
                } break;
                case SatPassThroughFlavor.Prolific:
                {
                    spt.CdbLength = 16;

                    spt.Cdb[0]  = 0xD8;
                    spt.Cdb[1]  = 0x15;
                    spt.Cdb[2]  = 0;
                    spt.Cdb[3]  = 0;
                    spt.Cdb[4]  = 0x06;
                    spt.Cdb[5]  = 0x7B;
                    spt.Cdb[6]  = 0;
                    spt.Cdb[7]  = 0;
                    spt.Cdb[8]  = 0x02;
                    spt.Cdb[9]  = 0;
                    spt.Cdb[10] = 0x01;
                    spt.Cdb[11] = 0;
                    spt.Cdb[12] = 0;
                    spt.Cdb[13] = 0;
                    spt.Cdb[14] = target;
                    spt.Cdb[15] = AtaProtocolConstants.IdentifyDeviceCommand;
                } break;
                case SatPassThroughFlavor.JMicron:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0]  = 0xDF;
                    spt.Cdb[1]  = 0x10;
                    spt.Cdb[2]  = 0;
                    spt.Cdb[3]  = 0x02;
                    spt.Cdb[4]  = 0;
                    spt.Cdb[5]  = 0;
                    spt.Cdb[6]  = 0x01;
                    spt.Cdb[7]  = 0;
                    spt.Cdb[8]  = 0;
                    spt.Cdb[9]  = 0;
                    spt.Cdb[10] = target;
                    spt.Cdb[11] = AtaProtocolConstants.IdentifyDeviceCommand;
                } break;
                case SatPassThroughFlavor.Cypress:
                {
                    spt.CdbLength = 16;

                    spt.Cdb[0]  = 0x24;
                    spt.Cdb[1]  = 0x24;
                    spt.Cdb[2]  = 0;
                    spt.Cdb[3]  = 0xBE;
                    spt.Cdb[4]  = 0x01;
                    spt.Cdb[5]  = 0;
                    spt.Cdb[6]  = 0;
                    spt.Cdb[7]  = 0x01;
                    spt.Cdb[8]  = 0;
                    spt.Cdb[9]  = 0;
                    spt.Cdb[10] = 0;
                    spt.Cdb[11] = target;
                    spt.Cdb[12] = AtaProtocolConstants.IdentifyDeviceCommand;
                    spt.Cdb[13] = 0;
                    spt.Cdb[14] = 0;
                    spt.Cdb[15] = 0;
                } break;
                case SatPassThroughFlavor.GenericSat:
                default:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (4 << 1);
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = 0;
                    spt.Cdb[4] = 1;
                    spt.Cdb[5] = 0;
                    spt.Cdb[6] = 0;
                    spt.Cdb[7] = 0;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = AtaProtocolConstants.IdentifyDeviceCommand;
                } break;
            }
        }

        /// <summary>
        /// Builds a SMART CDB using the bridge's data-read layout.
        /// </summary>
        /// <param name="spt">The pass-through header containing the CDB to fill.</param>
        /// <param name="target">The ATA device register value.</param>
        /// <param name="flavor">The bridge's ATA pass-through layout.</param>
        /// <param name="feature">The ATA SMART feature byte.</param>
        private static void BuildSmartCdb(
            ref SCSI_PASS_THROUGH spt,
            byte target,
            SatPassThroughFlavor flavor,
            byte feature)
        {
            Array.Clear(spt.Cdb, 0, spt.Cdb.Length);

            // Encode the ATA SMART task-file registers in the byte positions expected by the detected bridge firmware.
            switch (flavor)
            {
                case SatPassThroughFlavor.Asm1352R:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (0xE << 1);
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = feature;
                    spt.Cdb[4] = 0x01;
                    spt.Cdb[5] = 0x01;
                    spt.Cdb[6] = SmartCylinderLow;
                    spt.Cdb[7] = SmartCylinderHigh;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = SmartCommand;
                } break;
                case SatPassThroughFlavor.Realtek9220DP:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (4 << 1);
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = feature;
                    spt.Cdb[4] = 0x01;
                    spt.Cdb[5] = 0x01;
                    spt.Cdb[6] = SmartCylinderLow;
                    spt.Cdb[7] = SmartCylinderHigh;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = SmartCommand;
                } break;
                case SatPassThroughFlavor.Sunplus:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0]  = 0xF8;
                    spt.Cdb[1]  = 0;
                    spt.Cdb[2]  = 0x22;
                    spt.Cdb[3]  = 0x10;
                    spt.Cdb[4]  = 0x01;
                    spt.Cdb[5]  = feature;
                    spt.Cdb[6]  = 0x01;
                    spt.Cdb[7]  = 0;
                    spt.Cdb[8]  = SmartCylinderLow;
                    spt.Cdb[9]  = SmartCylinderHigh;
                    spt.Cdb[10] = target;
                    spt.Cdb[11] = SmartCommand;
                } break;
                case SatPassThroughFlavor.IoData:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0]  = 0xE3;
                    spt.Cdb[1]  = 0;
                    spt.Cdb[2]  = feature;
                    spt.Cdb[3]  = 0;
                    spt.Cdb[4]  = 0;
                    spt.Cdb[5]  = SmartCylinderLow;
                    spt.Cdb[6]  = SmartCylinderHigh;
                    spt.Cdb[7]  = target;
                    spt.Cdb[8]  = SmartCommand;
                    spt.Cdb[9]  = 0;
                    spt.Cdb[10] = 0;
                    spt.Cdb[11] = 0;
                } break;
                case SatPassThroughFlavor.Logitech:
                {
                    spt.CdbLength = 10;

                    spt.Cdb[0] = 0xE0;
                    spt.Cdb[1] = 0;
                    spt.Cdb[2] = feature;
                    spt.Cdb[3] = 0;
                    spt.Cdb[4] = 0;
                    spt.Cdb[5] = SmartCylinderLow;
                    spt.Cdb[6] = SmartCylinderHigh;
                    spt.Cdb[7] = target;
                    spt.Cdb[8] = SmartCommand;
                    spt.Cdb[9] = 0x4C;
                } break;
                case SatPassThroughFlavor.Prolific:
                {
                    spt.CdbLength = 16;

                    spt.Cdb[0]  = 0xD8;
                    spt.Cdb[1]  = 0x15;
                    spt.Cdb[2]  = 0;
                    spt.Cdb[3]  = feature;
                    spt.Cdb[4]  = 0x06;
                    spt.Cdb[5]  = 0x7B;
                    spt.Cdb[6]  = 0;
                    spt.Cdb[7]  = 0;
                    spt.Cdb[8]  = 0x02;
                    spt.Cdb[9]  = 0;
                    spt.Cdb[10] = 0x01;
                    spt.Cdb[11] = 0;
                    spt.Cdb[12] = SmartCylinderLow;
                    spt.Cdb[13] = SmartCylinderHigh;
                    spt.Cdb[14] = target;
                    spt.Cdb[15] = SmartCommand;
                } break;
                case SatPassThroughFlavor.JMicron:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0]  = 0xDF;
                    spt.Cdb[1]  = 0x10;
                    spt.Cdb[2]  = 0;
                    spt.Cdb[3]  = 0x02;
                    spt.Cdb[4]  = 0;
                    spt.Cdb[5]  = feature;
                    spt.Cdb[6]  = 0x01;
                    spt.Cdb[7]  = 0x01;
                    spt.Cdb[8]  = SmartCylinderLow;
                    spt.Cdb[9]  = SmartCylinderHigh;
                    spt.Cdb[10] = target;
                    spt.Cdb[11] = SmartCommand;
                } break;
                case SatPassThroughFlavor.Cypress:
                {
                    spt.CdbLength = 16;

                    spt.Cdb[0]  = 0x24;
                    spt.Cdb[1]  = 0x24;
                    spt.Cdb[2]  = 0;
                    spt.Cdb[3]  = 0xBE;
                    spt.Cdb[4]  = 0x01;
                    spt.Cdb[5]  = 0;
                    spt.Cdb[6]  = feature;
                    spt.Cdb[7]  = 0;
                    spt.Cdb[8]  = 0;
                    spt.Cdb[9]  = SmartCylinderLow;
                    spt.Cdb[10] = SmartCylinderHigh;
                    spt.Cdb[11] = target;
                    spt.Cdb[12] = SmartCommand;
                    spt.Cdb[13] = 0;
                    spt.Cdb[14] = 0;
                    spt.Cdb[15] = 0;
                } break;
                case SatPassThroughFlavor.GenericSat:
                default:
                {
                    spt.CdbLength = 12;

                    spt.Cdb[0] = 0xA1;
                    spt.Cdb[1] = (4 << 1);
                    spt.Cdb[2] = ((1 << 3) | (1 << 2) | 2);
                    spt.Cdb[3] = feature;
                    spt.Cdb[4] = 0x01;
                    spt.Cdb[5] = 1;
                    spt.Cdb[6] = SmartCylinderLow;
                    spt.Cdb[7] = SmartCylinderHigh;
                    spt.Cdb[8] = target;
                    spt.Cdb[9] = SmartCommand;
                } break;
            }
        }

        #endregion
    }
}
