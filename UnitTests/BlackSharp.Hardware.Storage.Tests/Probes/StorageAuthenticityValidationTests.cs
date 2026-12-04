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
    /// Verifies authenticity evidence against synthetic drive responses.
    /// </summary>
    [TestClass]
    public sealed class StorageAuthenticityValidationTests
    {
        #region Fields

        /// <summary>
        /// Marks a FARM field as supported and valid.
        /// </summary>
        private const ulong Valid = 0xC000000000000000;

        #endregion

        #region Public

        /// <summary>
        /// Verifies matching and mismatched identity fields in the ATA FARM wire format.
        /// </summary>
        [TestMethod]
        public void AtaIdentityUsesCompleteAndValidFarmFields()
        {
            // Arrange
            var identify = new byte[512];
            var farm     = new byte[512];

            WriteAtaText(identify, 20, 20, "ZA1B2C3D");
            WriteAtaText(identify, 46,  8, "SN04");

            farm.WriteUInt64LittleEndian(0, Valid | 1);
            farm.WriteUInt64LittleEndian(0x10, Valid | 0x31425A41);
            farm.WriteUInt64LittleEndian(0x18, Valid | 0x33443243);
            farm.WriteUInt64LittleEndian(0x70, Valid | 0x3034534E);
            farm.WriteUInt64LittleEndian(0x78, Valid | 0x20202020);

            // Act
            var matching = StorageAuthenticityIdentityParser.CompareAta(identify, farm);

            farm.WriteUInt64LittleEndian(0x18, Valid | 0x33453243);

            var mismatch = StorageAuthenticityIdentityParser.CompareAta(identify, farm);

            farm.WriteUInt64LittleEndian(0x18, 0x8000000033453243);
            farm.WriteUInt64LittleEndian(0x70, Valid | 0x3035534E);

            var firmwareMismatch = StorageAuthenticityIdentityParser.CompareAta(identify, farm);
            var unavailable      = StorageAuthenticityIdentityParser.CompareAta(new byte[42], farm);
            var truncated        = StorageAuthenticityIdentityParser.CompareAta(identify, farm.Take(24).ToArray());

            // Assert
            Assert.IsTrue(matching.CanCompare);
            Assert.IsFalse(matching.HasIdentityMismatch);

            Assert.AreEqual(StorageAuthenticityStatus.NoDiscrepancy, matching.Status);

            Assert.IsTrue(mismatch.HasIdentityMismatch);

            Assert.AreEqual("ZA1B2C3D", mismatch.ReportedSerial);
            Assert.AreEqual("ZA1B2C3E", mismatch.FarmSerial);
            Assert.AreEqual(StorageAuthenticityStatus.IdentityMismatch, mismatch.Status);

            Assert.IsTrue(firmwareMismatch.HasIdentityMismatch);

            Assert.IsNull(firmwareMismatch.FarmSerial);

            Assert.AreEqual("SN04", firmwareMismatch.ReportedFirmware);
            Assert.AreEqual("SN05", firmwareMismatch.FarmFirmware);

            Assert.IsFalse(unavailable.CanCompare);

            Assert.AreEqual(StorageAuthenticityStatus.Unavailable, unavailable.Status);

            Assert.IsNull(truncated);
        }

        /// <summary>
        /// Verifies the big-endian SAS FARM identity and the corresponding INQUIRY fields.
        /// </summary>
        [TestMethod]
        public void SasIdentityUsesInquiryAndUnitSerialVpd()
        {
            // Arrange
            var farm = new byte[180];
            farm[0]  = 0x7D;
            farm[1]  = 3;
            farm[3]  = 176;
            farm[7]  = 8;
            farm[17] = 1;
            farm[19] = 160;

            farm.WriteUInt64BigEndian(   8, Valid | 0x00004641524D4552);
            farm.WriteUInt64BigEndian(  20, Valid | 1);
            farm.WriteUInt64BigEndian(0x24, Valid | 0x5A413142);
            farm.WriteUInt64BigEndian(0x2C, Valid | 0x32433344);
            farm.WriteUInt64BigEndian(0x84, Valid | 0x534E3034);
            farm.WriteUInt64BigEndian(0x8C, Valid | 0x20202020);

            var inquiry = new byte[36];
            inquiry[4]  = 31;
            Encoding.ASCII.GetBytes("SN04").CopyTo(inquiry, 32);

            var serialPage = new byte[12];
            serialPage[1]  = 0x80;
            serialPage[3]  = 8;
            Encoding.ASCII.GetBytes("ZA1B2C3E").CopyTo(serialPage, 4);

            // Act
            var mismatch = StorageAuthenticityIdentityParser.CompareScsi(inquiry, serialPage, farm);

            serialPage[3] = 9;

            var malformedSerial = StorageAuthenticityIdentityParser.CompareScsi(inquiry, serialPage, farm);

            farm[19] = 40;

            var truncatedFarm = StorageAuthenticityIdentityParser.CompareScsi(inquiry, serialPage, farm);

            // Assert
            Assert.IsTrue(mismatch.HasIdentityMismatch);

            Assert.AreEqual("ZA1B2C3E", mismatch.ReportedSerial);
            Assert.AreEqual("ZA1B2C3D", mismatch.FarmSerial);
            Assert.AreEqual("SN04", mismatch.ReportedFirmware);
            Assert.AreEqual("SN04", mismatch.FarmFirmware);

            Assert.IsNull(malformedSerial.ReportedSerial);

            Assert.IsTrue(malformedSerial.CanCompare);
            Assert.IsFalse(malformedSerial.HasIdentityMismatch);

            Assert.IsNull(truncatedFarm);
        }

        /// <summary>
        /// Verifies that an exact ATA counterfeit firmware signature is reported.
        /// </summary>
        [TestMethod]
        public void KnownFirmwareReachesSnapshotStateAndReport()
        {
            // Arrange
            var device = new StorageDevice
            {
                BusType     = StorageBusType.Sata,
                DevicePath  = "mock-drive",
                ProductName = "Samsung SSD 870 EVO 500G",
            };

            var transport = new StorageProbeTestIoControl
            {
                AtaPassThroughHandler = ReadKnownFirmwareFixture,
            };

            // Act
            StorageUsageValidationProbe.Refresh(device, transport);
            StorageUsageValidationProbe.Refresh(device, transport);

            var snapshot = StorageDeviceCloneHelper.Clone(device);
            var states   = StorageHardwareStateFactory.Create("drive", snapshot);
            var report   = StorageHardwareReportBuilder.Build(snapshot);

            // Assert
            Assert.AreEqual(1, transport.AtaPassThroughCallCount);

            Assert.IsNull(snapshot.UsageValidation);

            Assert.IsTrue(snapshot.AuthenticityValidation.HasKnownFirmware);

            Assert.AreEqual(StorageAuthenticityStatus.KnownFirmware, snapshot.AuthenticityValidation.Status);

            Assert.AreEqual("W0201A0", snapshot.AuthenticityValidation.ReportedFirmware);
            Assert.AreEqual("4", states.Single(state => state.ID.EndsWith("/AuthenticityValidation", StringComparison.Ordinal)).RawValue);

            StringAssert.Contains(report, "AuthenticityValidation: KnownFirmware");
            StringAssert.Contains(report, "AuthenticityReportedFirmware: W0201A0");
        }

        /// <summary>
        /// Verifies that one matching field is insufficient to establish a known firmware signature.
        /// </summary>
        [TestMethod]
        public void KnownFirmwareRequiresExactModelAndRevision()
        {
            // Arrange
            var identify = new byte[512];

            WriteAtaText(identify, 46,  8, "W0201A0");
            WriteAtaText(identify, 54, 40, "Samsung SSD 870 EVO 1TB");

            // Act
            var otherModel = StorageAuthenticityIdentityParser.CheckAtaFirmware(identify);

            WriteAtaText(identify, 46,  8, "SVT03B6Q");
            WriteAtaText(identify, 54, 40, "Samsung SSD 870 EVO 500G");

            var otherFirmware = StorageAuthenticityIdentityParser.CheckAtaFirmware(identify);

            // Assert
            Assert.IsNull(otherModel);

            Assert.IsFalse(otherFirmware.HasKnownFirmware);

            Assert.AreEqual(StorageAuthenticityStatus.NoDiscrepancy, otherFirmware.Status);
        }

        #endregion

        #region Private

        /// <summary>
        /// Responds to an ATA IDENTIFY DEVICE request with the known firmware fixture.
        /// </summary>
        /// <param name="handle">The fake device handle.</param>
        /// <param name="request">The native ATA request bytes.</param>
        /// <param name="response">The native response buffer.</param>
        /// <param name="returned">The number of returned bytes.</param>
        /// <returns>Whether the identity was returned.</returns>
        private static bool ReadKnownFirmwareFixture(SafeFileHandle handle, byte[] request, byte[] response, out int returned)
        {
            var packet = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX_WITH_BUFFERS>(request);

            Assert.AreEqual((ushort)0x02, packet.Apt.AtaFlags);
            Assert.AreEqual((byte)0xEC, packet.Apt.CurrentTaskFile.bCommandReg);
            Assert.AreEqual((byte)1, packet.Apt.CurrentTaskFile.bSectorCountReg);

            WriteAtaText(packet.Buf, 46,  8, "W0201A0");
            WriteAtaText(packet.Buf, 54, 40, "Samsung SSD 870 EVO 500G");
            packet.Apt.CurrentTaskFile.bCommandReg = 0x50;

            var data = MarshalExtensions.GetBytes(packet);
            Buffer.BlockCopy(data, 0, response, 0, data.Length);

            returned = data.Length;

            return true;
        }

        /// <summary>
        /// Writes a space-padded ATA IDENTIFY string with its adjacent bytes swapped.
        /// </summary>
        /// <param name="buffer">The ATA sector.</param>
        /// <param name="offset">The byte offset of the field.</param>
        /// <param name="length">The length of the field in bytes.</param>
        /// <param name="value">The text to encode.</param>
        private static void WriteAtaText(byte[] buffer, int offset, int length, string value)
        {
            // ATA IDENTIFY presents each pair of characters in reverse wire order.
            for (int i = 0; i < length; ++i)
            {
                buffer[offset + (i ^ 1)] = i < value.Length ? (byte)value[i] : (byte)' ';
            }
        }

        #endregion
    }
}
