// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Smart;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Compares the drive's standard operating-hour counter with additional reliability logs.
    /// </summary>
    internal static class StorageUsageValidationProbe
    {
        #region Fields

        /// <summary>
        /// Limits additional log reads on repeated SMART refreshes.
        /// </summary>
        private static readonly long s_refreshIntervalTicks = Stopwatch.Frequency * 15L * 60L;

        /// <summary>
        /// Recognizes Seagate hard disk model numbers, including OEM suffixes.
        /// </summary>
        private static readonly Regex s_seagateModel =
            new(@"^ST\d{3,5}[A-Z]{2}[A-Z0-9]{3,5}(?:[- ].*)?$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// Recognizes WD, HGST and Toshiba hard disks with hour-based SMART counters.
        /// </summary>
        private static readonly Regex s_ataStatisticsModel =
            new(@"^(?:WDC |WD\d|HGST |HITACHI |H[CD]S\d|HU[HS]72|TOSHIBA (?:HD|DT|MG|MQ|MD)\d|(?:HD[WT]|DT|MG|MQ|MD)\d)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// Reads an ATA General Purpose Log sector.
        /// </summary>
        private const byte ReadLogExtCommand = 0x2F;

        /// <summary>
        /// Marks a data-in ATA command.
        /// </summary>
        private const ushort AtaDataIn = 0x02;

        /// <summary>
        /// Encodes a non-extended PIO data-in request.
        /// </summary>
        private const byte SatPioIn = 4 << 1;

        /// <summary>
        /// Selects ATA Device Statistics.
        /// </summary>
        private const byte DeviceStatisticsLog = 0x04;

        /// <summary>
        /// Selects Seagate's ATA FARM log.
        /// </summary>
        private const byte FarmLog = 0xA6;

        /// <summary>
        /// Marks a data-in ATA command with a 48-bit task file.
        /// </summary>
        private const ushort AtaReadFlags = 0x02 | 0x10;

        /// <summary>
        /// Identifies ATA PASS-THROUGH(16) in a SAT CDB.
        /// </summary>
        private const byte SatPassThroughCommand = 0x85;

        /// <summary>
        /// Encodes PIO data-in with the extend bit set.
        /// </summary>
        private const byte SatExtendedPioIn = (4 << 1) | 1;

        /// <summary>
        /// Requests data-in in blocks with the sector count as transfer length.
        /// </summary>
        private const byte SatBlockRead = 0x0E;

        /// <summary>
        /// Identifies SCSI LOG SENSE(10).
        /// </summary>
        private const byte LogSenseCommand = 0x4D;

        /// <summary>
        /// Selects the cumulative values of a SCSI log page.
        /// </summary>
        private const byte LogSenseCurrentCumulative = 0x40;

        /// <summary>
        /// Requested response allocation, in bytes, for SCSI LOG SENSE.
        /// </summary>
        private const ushort ScsiAllocationLength = 512;

        /// <summary>
        /// Timeout, in seconds, passed to each ATA or SCSI read request.
        /// </summary>
        private const int TimeoutSeconds = 2;

        #endregion

        #region Internal

        /// <summary>
        /// Reads available usage counters for the drive when the retry interval has elapsed.
        /// </summary>
        /// <param name="device">The physical drive and its most recently read SMART values.</param>
        /// <param name="ioControl">The storage transport used to read the logs.</param>
        internal static void Refresh(StorageDevice device, IStorageIoControl ioControl)
        {
            var now = Stopwatch.GetTimestamp();

            if (ioControl == null
             || device.IsRemovable
             || string.IsNullOrWhiteSpace(device.DevicePath)
             || (device.UsageValidationTimestamp.HasValue && now - device.UsageValidationTimestamp.Value < s_refreshIntervalTicks))
            {
                return;
            }

            var model = device.ProductName?.Trim() ?? string.Empty;

            if (model.Length == 0)
            {
                model = device.DisplayName?.Trim() ?? string.Empty;
            }

            bool seagate = s_seagateModel.IsMatch(model)
                        || IsSeagateVendor(device.VendorName)
                        || IsSeagateVendor(device.Scsi?.InquiryVendorID);

            bool ata = device.BusType == StorageBusType.Ata
                    || device.BusType == StorageBusType.Sata
                    || device.TransportKind == StorageTransportKind.Ata
                    || device.TransportKind == StorageTransportKind.Ahci;

            bool knownFirmwareCandidate = string.Equals(model, StorageAuthenticityIdentityParser.KnownCounterfeitAtaModel,
                StringComparison.OrdinalIgnoreCase);

            bool sat = device.BusType == StorageBusType.Usb
                    && (seagate || knownFirmwareCandidate || device.PowerOnHours.HasValue);

            bool sas = !ata && !sat && seagate
                    && (device.BusType == StorageBusType.Sas || device.BusType == StorageBusType.Scsi);

            if ((!ata && !sat && !sas)
             || device.TransportKind == StorageTransportKind.Nvme
             || device.BusType == StorageBusType.Nvme
             || device.BusType == StorageBusType.RAID
             || (!seagate && !knownFirmwareCandidate && !s_ataStatisticsModel.IsMatch(model)))
            {
                return;
            }

            var standard = sas ? null : device.PowerOnHours;

            if (standard == uint.MaxValue)
            {
                standard = null;
            }

            if (!sas && !seagate && !knownFirmwareCandidate && !standard.HasValue)
            {
                return;
            }

            // Throttle repeated attempts.
            device.UsageValidationTimestamp = now;

            bool linux = ioControl is LinuxStorageIoControl;
            var access = linux ? DesiredAccess.GenericRead : DesiredAccess.GenericRead | DesiredAccess.GenericWrite;

            using var handle = ioControl.OpenDevice(
                device.DevicePath,
                access,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                if (!knownFirmwareCandidate)
                {
                    device.UsageValidation ??= new StorageUsageValidation(standard, null, null);
                }

                return;
            }

            if (knownFirmwareCandidate)
            {
                var identify  = ReadAtaIdentify(ioControl, handle, sat || linux);
                var signature = StorageAuthenticityIdentityParser.CheckAtaFirmware(identify);

                if (signature != null)
                {
                    device.AuthenticityValidation = signature;
                }

                return;
            }

            ulong? farm       = null;
            ulong? statistics = null;

            if (sas)
            {
                standard = StorageUsageLogParser.ReadScsiBackgroundHours(
                    ReadScsiLog(ioControl, handle, StorageUsageLogParser.ScsiBackgroundScanPage, 0));

                var farmLog = ReadScsiLog(ioControl, handle, StorageUsageLogParser.ScsiFarmPage, StorageUsageLogParser.ScsiFarmSubpage);

                farm = StorageUsageLogParser.ReadScsiFarmHours(farmLog);

                if (StorageAuthenticityIdentityParser.CompareScsi(null, null, farmLog) != null)
                {
                    var inquiry = ReadScsiInquiry(ioControl, handle, false, 0, ScsiInquiryProbe.InquiryAllocationLength);
                    var serial  = ReadScsiInquiry(ioControl, handle, true, ScsiInquiryProbe.UnitSerialPageCode, ScsiInquiryProbe.VpdSerialAllocationLength);

                    UpdateAuthenticity(device, StorageAuthenticityIdentityParser.CompareScsi(inquiry, serial, farmLog));
                }
            }
            else
            {
                if (seagate)
                {
                    var sector = StorageUsageLogParser.ReadAtaFarmDriveInformationSector(
                        ReadAtaSector(ioControl, handle, sat || linux, FarmLog, 0));

                    if (sector.HasValue)
                    {
                        var farmPage = ReadAtaSector(ioControl, handle, sat || linux, FarmLog, sector.Value);

                        farm = StorageUsageLogParser.ReadAtaFarmHours(farmPage);

                        if (StorageAuthenticityIdentityParser.CompareAta(null, farmPage) != null)
                        {
                            var identify = ReadAtaIdentify(ioControl, handle, sat || linux);

                            UpdateAuthenticity(device, StorageAuthenticityIdentityParser.CompareAta(identify, farmPage));
                        }
                    }
                }

                if (standard.HasValue)
                {
                    statistics = StorageUsageLogParser.ReadAtaStatisticsHours(
                        ReadAtaSector(ioControl, handle, sat || linux, DeviceStatisticsLog,
                            StorageUsageLogParser.AtaStatisticsPage));
                }
            }

            var result = new StorageUsageValidation(standard, farm, statistics);

            // Keep an earlier discrepancy if its reference log is temporarily unavailable.
            var previous = device.UsageValidation;

            if (previous?.HasDiscrepancy == true && !result.HasDiscrepancy
             && ((previous.FarmPowerOnHours.HasValue && !result.FarmPowerOnHours.HasValue)
              || (previous.DeviceStatisticsPowerOnHours.HasValue && !result.DeviceStatisticsPowerOnHours.HasValue)))
            {
                return;
            }

            if (result.CanCompare || previous?.CanCompare != true)
            {
                device.UsageValidation = result;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Updates authenticity evidence when the probe returns a comparable pair or no prior pair is available.
        /// </summary>
        /// <param name="device">The drive that supplied the responses.</param>
        /// <param name="result">The FARM identity comparison.</param>
        private static void UpdateAuthenticity(StorageDevice device, StorageAuthenticityValidation result)
        {
            if (result != null && (result.CanCompare || device.AuthenticityValidation?.CanCompare != true))
            {
                device.AuthenticityValidation = result;
            }
        }

        /// <summary>
        /// Reads the ATA identity.
        /// </summary>
        /// <param name="ioControl">The storage transport.</param>
        /// <param name="handle">The open device handle.</param>
        /// <param name="sat">Whether to use SCSI-to-ATA translation.</param>
        /// <returns>The identity sector, or <see langword="null"/> on failure.</returns>
        private static byte[] ReadAtaIdentify(IStorageIoControl ioControl, SafeFileHandle handle, bool sat)
        {
            if (sat)
            {
                var cdb = new byte[16];
                cdb[0]  = SatPassThroughCommand;
                cdb[1]  = SatPioIn;
                cdb[2]  = SatBlockRead;
                cdb[6]  = 1;
                cdb[13] = 0xA0;
                cdb[14] = AtaProtocolConstants.IdentifyDeviceCommand;

                return ReadScsi(ioControl, handle, cdb, AtaProtocolConstants.SectorSize);
            }

            var taskFile = new IDEREGS
            {
                bSectorCountReg = 1,
                bDriveHeadReg   = 0xA0,
                bCommandReg     = AtaProtocolConstants.IdentifyDeviceCommand,
            };

            return ReadAta(ioControl, handle, taskFile, default, AtaDataIn);
        }

        /// <summary>
        /// Reads standard or vital product identity data from a SCSI device.
        /// </summary>
        /// <param name="ioControl">The storage transport.</param>
        /// <param name="handle">The open device handle.</param>
        /// <param name="vpd">Whether to request vital product data.</param>
        /// <param name="page">The requested page code.</param>
        /// <param name="length">The maximum response length.</param>
        /// <returns>The INQUIRY response, or <see langword="null"/> on failure.</returns>
        private static byte[] ReadScsiInquiry(IStorageIoControl ioControl, SafeFileHandle handle, bool vpd, byte page, byte length)
        {
            var cdb = ScsiInquiryProbe.CreateInquiryCdb(vpd, page, length);

            return ReadScsi(ioControl, handle, cdb, length);
        }

        /// <summary>
        /// Checks a reported vendor field for the Seagate name.
        /// </summary>
        /// <param name="vendor">The reported vendor field.</param>
        /// <returns>Whether the field identifies Seagate.</returns>
        private static bool IsSeagateVendor(string vendor)
        {
            return string.Equals(vendor?.Trim(), "Seagate", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Reads a single sector from an ATA General Purpose Log.
        /// </summary>
        /// <param name="ioControl">The storage transport.</param>
        /// <param name="handle">The open device handle.</param>
        /// <param name="sat">Whether to use explicit SCSI-to-ATA translation.</param>
        /// <param name="log">The log address.</param>
        /// <param name="sector">The sector index within the log.</param>
        /// <returns>The returned sector, or <see langword="null"/> on failure.</returns>
        private static byte[] ReadAtaSector(IStorageIoControl ioControl, SafeFileHandle handle, bool sat, byte log, ushort sector)
        {
            const int SectorSize = AtaProtocolConstants.SectorSize;

            if (sat)
            {
                var cdb = new byte[16];
                cdb[0]  = SatPassThroughCommand;
                cdb[1]  = SatExtendedPioIn;
                cdb[2]  = SatBlockRead;
                cdb[6]  = 1;
                cdb[8]  = log;
                cdb[10] = (byte)sector;
                cdb[9]  = (byte)(sector >> 8);
                cdb[13] = 0x40;
                cdb[14] = ReadLogExtCommand;

                return ReadScsi(ioControl, handle, cdb, SectorSize);
            }

            var taskFile = new IDEREGS
            {
                bSectorCountReg  = 1,
                bSectorNumberReg = log,
                bCylLowReg       = (byte)sector,
                bDriveHeadReg    = 0x40,
                bCommandReg      = ReadLogExtCommand,
            };

            var previousTaskFile = new IDEREGS { bCylLowReg = (byte)(sector >> 8) };

            return ReadAta(ioControl, handle, taskFile, previousTaskFile, AtaReadFlags);
        }

        /// <summary>
        /// Reads one sector using Windows ATA pass-through.
        /// </summary>
        /// <param name="ioControl">The storage transport.</param>
        /// <param name="handle">The open device handle.</param>
        /// <param name="taskFile">The command and low ATA registers.</param>
        /// <param name="previousTaskFile">The high ATA registers for an extended command.</param>
        /// <param name="flags">The ATA pass-through data direction and register width.</param>
        /// <returns>The transferred sector, or <see langword="null"/> on failure.</returns>
        private static byte[] ReadAta(IStorageIoControl ioControl, SafeFileHandle handle, IDEREGS taskFile, IDEREGS previousTaskFile, ushort flags)
        {
            const int SectorSize = AtaProtocolConstants.SectorSize;

            var request = ATA_PASS_THROUGH_EX_WITH_BUFFERS.CreateDefault();

            request.Apt.Length             = (ushort)Marshal.SizeOf<ATA_PASS_THROUGH_EX>();
            request.Apt.TimeOutValue       = TimeoutSeconds;
            request.Apt.AtaFlags           = flags;
            request.Apt.DataTransferLength = SectorSize;
            request.Apt.DataBufferOffset   = (ulong)Marshal.OffsetOf<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(
                nameof(ATA_PASS_THROUGH_EX_WITH_BUFFERS.Buf)).ToInt64();

            request.Apt.CurrentTaskFile  = taskFile;
            request.Apt.PreviousTaskFile = previousTaskFile;

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryAtaPassThrough(handle, buffer, buffer, out int returned)
             || returned < (int)request.Apt.DataBufferOffset + SectorSize)
            {
                return null;
            }

            var response = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(buffer);
            byte status  = response.Apt.CurrentTaskFile.bCommandReg;

            // Windows replaces the command register with ATA status.
            if ((status & 0xA1) != 0)
            {
                return null;
            }

            return response.Buf;
        }

        /// <summary>
        /// Reads the cumulative SCSI log page and subpage.
        /// </summary>
        /// <param name="ioControl">The storage transport.</param>
        /// <param name="handle">The open device handle.</param>
        /// <param name="page">The log page code.</param>
        /// <param name="subpage">The log subpage code.</param>
        /// <returns>The returned payload, or <see langword="null"/> on failure.</returns>
        private static byte[] ReadScsiLog(IStorageIoControl ioControl, SafeFileHandle handle, byte page, byte subpage)
        {
            var cdb = new byte[10];
            cdb[0]  = LogSenseCommand;
            cdb[2]  = (byte)(LogSenseCurrentCumulative | page);
            cdb[3]  = subpage;
            cdb[7]  = (byte)(ScsiAllocationLength >> 8);
            cdb[8]  = (byte)(ScsiAllocationLength & byte.MaxValue);

            return ReadScsi(ioControl, handle, cdb, ScsiAllocationLength);
        }

        /// <summary>
        /// Executes a data-in SCSI command through the platform transport.
        /// </summary>
        /// <param name="ioControl">The storage transport.</param>
        /// <param name="handle">The open device handle.</param>
        /// <param name="cdb">The SCSI command descriptor block.</param>
        /// <param name="length">The maximum data length in bytes.</param>
        /// <returns>The returned payload, or <see langword="null"/> on failure.</returns>
        private static byte[] ReadScsi(IStorageIoControl ioControl, SafeFileHandle handle, byte[] cdb, int length)
        {
            if (ioControl is LinuxStorageIoControl)
            {
                return LinuxStorageIoControl.TryReadScsiCommand(handle, cdb, length, TimeoutSeconds, out var data)
                    ? data
                    : null;
            }

            var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();

            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.CdbLength          = (byte)cdb.Length;
            request.Spt.SenseInfoLength    = (byte)request.SenseBuf.Length;
            request.Spt.DataIn             = 1;
            request.Spt.DataTransferLength = (uint)length;
            request.Spt.TimeOutValue       = TimeoutSeconds;

            request.Spt.DataBufferOffset   = (ulong)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(
                nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt64();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(
                nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt64();

            Buffer.BlockCopy(cdb, 0, request.Spt.Cdb, 0, cdb.Length);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out int returned))
            {
                return null;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);
            int count    = Math.Min(length, Math.Min((int)response.Spt.DataTransferLength, returned - (int)request.Spt.DataBufferOffset));

            if (response.Spt.ScsiStatus != 0 || count <= 0)
            {
                return null;
            }

            var payload = response.DataBuf;

            Array.Resize(ref payload, count);

            return payload;
        }

        #endregion
    }
}
