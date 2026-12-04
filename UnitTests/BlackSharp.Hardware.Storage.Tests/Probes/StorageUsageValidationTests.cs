// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Reporting;
using BlackSharp.Hardware.Storage.Smart;
using Microsoft.Win32.SafeHandles;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies reliability log parsing and publication using synthetic drive responses.
    /// </summary>
    [TestClass]
    public sealed class StorageUsageValidationTests
    {
        #region Fields

        /// <summary>
        /// Marks the synthetic FARM fields as supported and valid.
        /// </summary>
        private const ulong Valid = 0xC000000000000000;

        #endregion

        #region Public

        /// <summary>
        /// Verifies that the ATA probe reads the FARM header, drive information and Device Statistics once per interval.
        /// </summary>
        [TestMethod]
        public void AtaProbePublishesBothCountersInSnapshotsAndReports()
        {
            // Arrange
            var device = new StorageDevice
            {
                BusType     = StorageBusType.Sata,
                DevicePath  = "mock-drive",
                ProductName = "ST16000NM001G",
            };

            device.SmartAttributes.Add(new SmartAttributeEntry { ID = 9, RawValue = 12 });

            var transport = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = ReadAtaFixture,
            };

            // Act
            StorageUsageValidationProbe.Refresh(device, transport);
            StorageUsageValidationProbe.Refresh(device, transport);

            var snapshot = StorageDeviceCloneHelper.Clone(device);
            var states   = StorageHardwareStateFactory.Create("drive", snapshot);
            var report   = StorageHardwareReportBuilder.Build(snapshot);

            // Assert
            Assert.AreEqual(3, transport.AtaPassThroughCallCount);

            Assert.IsTrue(snapshot.UsageValidation.CanCompare);
            Assert.IsTrue(snapshot.UsageValidation.HasDiscrepancy);

            Assert.AreEqual(12ul, snapshot.UsageValidation.StandardPowerOnHours);
            Assert.AreEqual(18000ul, snapshot.UsageValidation.FarmPowerOnHours);
            Assert.AreEqual(17999ul, snapshot.UsageValidation.DeviceStatisticsPowerOnHours);
            Assert.AreEqual("UsageValidationDiscrepancy", states.Single(state => state.ID.EndsWith("/UsageValidation", StringComparison.Ordinal)).RawValue);

            StringAssert.Contains(report, "UsageValidationFarmHours");
            StringAssert.Contains(report, "18000");
        }

        /// <summary>
        /// Verifies that zero is a valid count and invalid or truncated counters cannot trigger an alert.
        /// </summary>
        [TestMethod]
        public void AtaParsersRejectInvalidValuesAndPreserveZero()
        {
            // Arrange
            var page = new byte[512];

            page.WriteUInt64LittleEndian(0, Valid | 1);
            page.WriteUInt64LittleEndian(0x98, Valid);

            // Act and assert
            Assert.AreEqual(0ul, StorageUsageLogParser.ReadAtaFarmHours(page));

            Assert.IsNull(StorageUsageLogParser.ReadAtaFarmHours(new byte[159]));

            Assert.IsFalse(new StorageUsageValidation(12, null, null).CanCompare);
            Assert.IsFalse(new StorageUsageValidation(12, 13, null).HasDiscrepancy);
            Assert.IsFalse(new StorageUsageValidation(14, 12, null).HasDiscrepancy);
            Assert.IsTrue(new StorageUsageValidation(0, 2, null).HasDiscrepancy);

            page.WriteUInt64LittleEndian(0x98, 0x8000000000004000);

            Assert.IsNull(StorageUsageLogParser.ReadAtaFarmHours(page));

            page[0] = 1;
            page[2] = 1;
            page.WriteUInt64LittleEndian(0x10, 0xE000000000000000);

            Assert.IsNull(StorageUsageLogParser.ReadAtaStatisticsHours(page));
        }

        /// <summary>
        /// Verifies big-endian SAS counters and rejects an incomplete drive information parameter.
        /// </summary>
        [TestMethod]
        public void SasParsersValidateLogParameters()
        {
            // Arrange
            var farm = new byte[180];
            farm[0]  = 0x7D;
            farm[1]  = 3;
            farm[3]  = 176;
            farm[7]  = 8;
            farm[19] = 160;
            farm[17] = 1;

            farm.WriteUInt64BigEndian(  8, Valid | 0x00004641524D4552);
            farm.WriteUInt64BigEndian( 20, Valid | 1);
            farm.WriteUInt64BigEndian(172, Valid | 18000);

            var background = new byte[20];
            background[0] = 0x15;
            background[3] = 16;
            background[7] = 12;
            background.WriteUInt32BigEndian(8, 759);

            // Act and assert
            Assert.AreEqual(18000ul, StorageUsageLogParser.ReadScsiFarmHours(farm));
            Assert.AreEqual(12ul, StorageUsageLogParser.ReadScsiBackgroundHours(background));

            farm[19] = 159;

            Assert.IsNull(StorageUsageLogParser.ReadScsiFarmHours(farm));
        }

        /// <summary>
        /// Verifies the extended SAT command for a SATA disk attached through USB.
        /// </summary>
        [TestMethod]
        public void UsbSatRequestsExtendedAtaLogSectors()
        {
            // Arrange
            var device = new StorageDevice
            {
                BusType     = StorageBusType.Usb,
                DevicePath  = "mock-usb-drive",
                ProductName = "ST16000NM001G",
            };

            device.SmartAttributes.Add(new SmartAttributeEntry { ID = 9, RawValue = 12 });

            var transport = new StorageProbeTestIoControl
            {
                ScsiPassThroughHandler = ReadSatFixture,
            };

            // Act
            StorageUsageValidationProbe.Refresh(device, transport);

            // Assert
            Assert.AreEqual(3, transport.ScsiPassThroughCallCount);
            Assert.AreEqual(0, transport.AtaPassThroughCallCount);
            Assert.AreEqual(18000ul, device.UsageValidation.FarmPowerOnHours);
        }

        /// <summary>
        /// Verifies that truncated SAS responses do not discard previously collected usage or identity evidence.
        /// </summary>
        [TestMethod]
        public void SasProbeRetainsComparableEvidenceAcrossTruncatedResponses()
        {
            // Arrange
            var device = new StorageDevice
            {
                BusType     = StorageBusType.Sas,
                DevicePath  = "mock-sas-drive",
                DisplayName = " ST16000NM002G "
            };
            var transport = new StorageProbeTestIoControl { ScsiPassThroughHandler = ReadSasFixture };

            // Act
            StorageUsageValidationProbe.Refresh(device, transport);

            var usage        = device.UsageValidation;
            var authenticity = device.AuthenticityValidation;

            device.UsageValidationTimestamp  = null;
            transport.ScsiPassThroughHandler = ReadTruncatedScsiFixture;
            StorageUsageValidationProbe.Refresh(device, transport);

            // Assert
            Assert.AreEqual(6, transport.ScsiPassThroughCallCount);
            Assert.AreEqual(0, transport.AtaPassThroughCallCount);
            Assert.IsNotNull(usage);
            Assert.IsTrue(usage.HasDiscrepancy);
            Assert.AreEqual(12ul, usage.StandardPowerOnHours);
            Assert.AreEqual(18000ul, usage.FarmPowerOnHours);
            Assert.IsNull(usage.DeviceStatisticsPowerOnHours);
            Assert.IsNotNull(authenticity);
            Assert.AreEqual(StorageAuthenticityStatus.IdentityMismatch, authenticity.Status);
            Assert.AreEqual("ZA1B2C3D", authenticity.FarmSerial);
            Assert.AreEqual("ZA1B2C3E", authenticity.ReportedSerial);
            Assert.AreSame(usage, device.UsageValidation);
            Assert.AreSame(authenticity, device.AuthenticityValidation);
        }

        /// <summary>
        /// Creates an incomplete comparison from the SMART value when opening the physical disk fails.
        /// </summary>
        [TestMethod]
        public void OpenFailurePreservesStandardCounterAsUnverified()
        {
            // Arrange
            var device = new StorageDevice
            {
                BusType     = StorageBusType.Sata,
                DevicePath  = "inaccessible-drive",
                ProductName = "ST16000NM001G"
            };
            device.SmartAttributes.Add(new SmartAttributeEntry { ID = 9, RawValue = 12 });

            var transport = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            // Act
            StorageUsageValidationProbe.Refresh(device, transport);

            // Assert
            Assert.AreEqual(1, transport.OpenDeviceCallCount);
            Assert.AreEqual(0, transport.AtaPassThroughCallCount);
            Assert.AreEqual(12ul, device.UsageValidation.StandardPowerOnHours);
            Assert.IsFalse(device.UsageValidation.CanCompare);
            Assert.IsNull(device.AuthenticityValidation);
        }

        #endregion

        #region Private

        /// <summary>
        /// Provides LOG SENSE and INQUIRY replies from a synthetic SAS disk.
        /// </summary>
        /// <param name="handle">The fake device handle.</param>
        /// <param name="request">The submitted SCSI packet.</param>
        /// <param name="response">The buffer that receives the SCSI reply.</param>
        /// <param name="returned">Receives the length of the SCSI reply.</param>
        /// <returns>Whether the command is supported by the fixture.</returns>
        private static bool ReadSasFixture(SafeFileHandle handle, byte[] request, byte[] response, out int returned)
        {
            var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
            var cdb    = packet.Spt.Cdb;
            var data   = packet.DataBuf;
            int size;

            if (cdb[0] == 0x4D && cdb[2] == 0x55 && cdb[3] == 0)
            {
                size    = 20;
                data[0] = 0x15;
                data[3] = 16;
                data[7] = 12;
                data.WriteUInt32BigEndian(8, 759);
            }
            else if (cdb[0] == 0x4D && cdb[2] == 0x7D && cdb[3] == 3)
            {
                size     = 180;
                data[0]  = 0x7D;
                data[1]  = 3;
                data[3]  = 176;
                data[7]  = 8;
                data[17] = 1;
                data[19] = 160;
                data.WriteUInt64BigEndian(   8, Valid | 0x00004641524D4552);
                data.WriteUInt64BigEndian(  20, Valid | 1);
                data.WriteUInt64BigEndian(0x24, Valid | 0x5A413142);
                data.WriteUInt64BigEndian(0x2C, Valid | 0x32433344);
                data.WriteUInt64BigEndian(0x84, Valid | 0x534E3034);
                data.WriteUInt64BigEndian(0x8C, Valid | 0x20202020);
                data.WriteUInt64BigEndian( 172, Valid | 18000);
            }
            else if (cdb[0] == 0x12 && cdb[1] == 0 && cdb[2] == 0)
            {
                size    = 36;
                data[4] = 31;
                Encoding.ASCII.GetBytes("SN04").CopyTo(data, 32);
            }
            else if (cdb[0] == 0x12 && cdb[1] == 1 && cdb[2] == 0x80)
            {
                size    = 12;
                data[1] = 0x80;
                data[3] = 8;
                Encoding.ASCII.GetBytes("ZA1B2C3E").CopyTo(data, 4);
            }
            else
            {
                returned = 0;
                return false;
            }

            packet.Spt.DataTransferLength = (uint)size;
            var bytes = MarshalExtensions.GetBytes(packet);
            Buffer.BlockCopy(bytes, 0, response, 0, bytes.Length);
            returned = (int)packet.Spt.DataBufferOffset + size;

            return true;
        }

        /// <summary>
        /// Reports a successful SCSI call that contains only the request header.
        /// </summary>
        /// <param name="handle">The fake device handle.</param>
        /// <param name="request">The submitted SCSI packet.</param>
        /// <param name="response">The buffer that receives the SCSI reply.</param>
        /// <param name="returned">Receives the length of the SCSI reply.</param>
        /// <returns><see langword="true"/> to represent a successful transport call.</returns>
        private static bool ReadTruncatedScsiFixture(SafeFileHandle handle, byte[] request, byte[] response, out int returned)
        {
            var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);

            returned = (int)packet.Spt.DataBufferOffset;

            return true;
        }

        /// <summary>
        /// Returns synthetic FARM and Device Statistics sectors for an extended SAT request.
        /// </summary>
        /// <param name="handle">The fake device handle.</param>
        /// <param name="request">The SCSI pass-through request.</param>
        /// <param name="response">The SCSI pass-through response buffer.</param>
        /// <param name="returned">The number of returned bytes.</param>
        /// <returns>Whether the synthetic sector exists.</returns>
        private static bool ReadSatFixture(SafeFileHandle handle, byte[] request, byte[] response, out int returned)
        {
            var packet = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(request);
            var cdb    = packet.Spt.Cdb;

            Assert.AreEqual((byte)16, packet.Spt.CdbLength);
            Assert.AreEqual((byte)0x85, cdb[0]);
            Assert.AreEqual((byte)0x09, cdb[1]);
            Assert.AreEqual((byte)0x0E, cdb[2]);
            Assert.AreEqual((byte)1, cdb[6]);
            Assert.AreEqual((byte)0x2F, cdb[14]);

            if (cdb[8] == 0xA6 && cdb[9] == 0 && cdb[10] == 0)
            {
                packet.DataBuf.WriteUInt64LittleEndian(0, Valid | 0x00004641524D4552);
                packet.DataBuf.WriteUInt64LittleEndian(0x28, Valid | (256ul * 512));
            }
            else if (cdb[8] == 0xA6 && cdb[9] == 1 && cdb[10] == 0 && cdb[12] == 0)
            {
                packet.DataBuf.WriteUInt64LittleEndian(0, Valid | 1);
                packet.DataBuf.WriteUInt64LittleEndian(0x98, Valid | 18000);
            }
            else if (cdb[8] == 4 && cdb[9] == 0 && cdb[10] == 1)
            {
                packet.DataBuf[0] = 1;
                packet.DataBuf[2] = 1;
                packet.DataBuf.WriteUInt64LittleEndian(0x10, Valid | 17999);
            }
            else
            {
                returned = 0;
                return false;
            }

            var data = MarshalExtensions.GetBytes(packet);
            Buffer.BlockCopy(data, 0, response, 0, data.Length);

            returned = data.Length;

            return true;
        }

        /// <summary>
        /// Responds to ATA READ LOG EXT with the requested synthetic sector.
        /// </summary>
        /// <param name="handle">The fake device handle.</param>
        /// <param name="request">The native ATA request bytes.</param>
        /// <param name="response">The native response buffer.</param>
        /// <param name="returned">The number of returned bytes.</param>
        /// <returns>Whether the requested log sector exists in the fixture.</returns>
        private static bool ReadAtaFixture(SafeFileHandle handle, byte[] request, byte[] response, out int returned)
        {
            var packet = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);

            Assert.AreEqual((ushort)0x12, packet.Apt.AtaFlags);
            Assert.AreEqual((byte)0x2F, packet.Apt.CurrentTaskFile.bCommandReg);
            Assert.AreEqual((byte)1, packet.Apt.CurrentTaskFile.bSectorCountReg);

            byte log    = packet.Apt.CurrentTaskFile.bSectorNumberReg;
            byte sector = packet.Apt.CurrentTaskFile.bCylLowReg;

            if (log == 0xA6 && sector == 0)
            {
                packet.Buf.WriteUInt64LittleEndian(0, Valid | 0x00004641524D4552);
                packet.Buf.WriteUInt64LittleEndian(0x28, Valid | 16384);
            }
            else if (log == 0xA6 && sector == 32)
            {
                packet.Buf.WriteUInt64LittleEndian(0, Valid | 1);
                packet.Buf.WriteUInt64LittleEndian(0x98, Valid | 18000);
            }
            else if (log == 4 && sector == 1)
            {
                packet.Buf[0] = 1;
                packet.Buf[2] = 1;
                packet.Buf.WriteUInt64LittleEndian(0x10, Valid | 17999);
            }
            else
            {
                returned = 0;
                return false;
            }

            packet.Apt.CurrentTaskFile.bCommandReg = 0x50;

            var data = MarshalExtensions.GetBytes(packet);
            Buffer.BlockCopy(data, 0, response, 0, data.Length);

            returned = data.Length;

            return true;
        }

        #endregion
    }
}
