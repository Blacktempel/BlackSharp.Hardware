// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage probe parser.
    /// </summary>
    [TestClass]
    public sealed class StorageProbeParserTests
    {
        #region Public

        /// <summary>
        /// Verifies that standard ATA identify applies model serial and firmware.
        /// </summary>
        [TestMethod]
        public void StandardAtaIdentifyAppliesModelSerialAndFirmware()
        {
            // Arrange
            var identify = StorageTestData.CreateAtaIdentify("ATA-SERIAL", "FW12", "BlackSharp ATA SSD");

            var device = new StorageDevice
            {
                DisplayName = "Unknown Disk",
            };

            // Act
            StandardAtaProbe.ApplyAtaIdentify(device, identify);

            // Assert
            Assert.AreEqual("BlackSharp ATA SSD", device.ProductName    );
            Assert.AreEqual("BlackSharp ATA SSD", device.DisplayName    );
            Assert.AreEqual("ATA-SERIAL"        , device.SerialNumber   );
            Assert.AreEqual("FW12"              , device.ProductRevision);
        }

        /// <summary>
        /// Verifies that standard ATA identify preserves concrete display name and rejects short data.
        /// </summary>
        [TestMethod]
        public void StandardAtaIdentifyPreservesConcreteDisplayNameAndRejectsShortData()
        {
            // Arrange
            var device = new StorageDevice
            {
                DisplayName = "Friendly Name",
                ProductName = "Existing Product",
            };

            StandardAtaProbe.ApplyAtaIdentify(device, new byte[511]);

            // Act
            StandardAtaProbe.ApplyAtaIdentify(device, null         );

            // Assert
            Assert.AreEqual("Existing Product", device.ProductName);

            StandardAtaProbe.ApplyAtaIdentify(
                device,
                StorageTestData.CreateAtaIdentify("SERIAL", "1.0", "Detected Product"));

            Assert.AreEqual("Detected Product", device.ProductName);
            Assert.AreEqual("Friendly Name"   , device.DisplayName);
        }

        /// <summary>
        /// Verifies that SCSI inquiry records the original inquiry fields and fills only missing device identity fields.
        /// </summary>
        [TestMethod]
        public void ScsiInquiryAppliesFlagsAndIdentityWithoutOverwritingExistingValues()
        {
            // Arrange
            var inquiry = CreateScsiInquiry(5, true, "VENDOR", "PRODUCT", "R1");

            var device = new StorageDevice
            {
                VendorName      = "Existing Vendor",
                ProductRevision = "Existing Revision",
                DisplayName     = "Unknown Disk",
            };

            // Act
            ScsiInquiryProbe.ApplyInquiryStrings(device, inquiry);

            // Assert
            Assert.AreEqual((byte)5, device.Scsi.PeripheralDeviceType);

            Assert.IsTrue(device.Scsi.RemovableMedia);

            Assert.AreEqual("VENDOR"           , device.Scsi.InquiryVendorID       );
            Assert.AreEqual("PRODUCT"          , device.Scsi.InquiryProductID      );
            Assert.AreEqual("R1"               , device.Scsi.InquiryProductRevision);
            Assert.AreEqual("Existing Vendor"  , device.VendorName                 );
            Assert.AreEqual("PRODUCT"          , device.ProductName                );
            Assert.AreEqual("PRODUCT"          , device.DisplayName                );
            Assert.AreEqual("Existing Revision", device.ProductRevision            );
        }

        /// <summary>
        /// Verifies that SCSI inquiry rejects short data and preserves existing SCSI identity.
        /// </summary>
        [TestMethod]
        public void ScsiInquiryRejectsShortDataAndPreservesExistingScsiIdentity()
        {
            // Arrange
            var device = new StorageDevice();

            device.Scsi.InquiryVendorID        = "OLD-VENDOR";
            device.Scsi.InquiryProductID       = "OLD-PRODUCT";
            device.Scsi.InquiryProductRevision = "OLD-REV";

            ScsiInquiryProbe.ApplyInquiryStrings(device, null        );
            ScsiInquiryProbe.ApplyInquiryStrings(device, new byte[35]);

            // Act
            ScsiInquiryProbe.ApplyInquiryStrings(device, CreateScsiInquiry(0, false, "NEW", "NEW-PRODUCT", "NEW"));

            // Assert
            Assert.AreEqual("OLD-VENDOR" , device.Scsi.InquiryVendorID       );
            Assert.AreEqual("OLD-PRODUCT", device.Scsi.InquiryProductID      );
            Assert.AreEqual("OLD-REV"    , device.Scsi.InquiryProductRevision);
        }

        /// <summary>
        /// Verifies that SCSI unit serial uses declared available payload and preserves existing serial.
        /// </summary>
        [TestMethod]
        public void ScsiUnitSerialUsesDeclaredAvailablePayloadAndPreservesExistingSerial()
        {
            // Arrange
            var page = new byte[10];

            page[1] = 0x80;
            page[2] = 0;
            page[3] = 20;

            Encoding.ASCII.GetBytes("ABC123").CopyTo(page, 4);

            var device = new StorageDevice();

            // Act
            ScsiInquiryProbe.ApplyUnitSerial(device, page);

            // Assert
            Assert.AreEqual("ABC123", device.SerialNumber);

            ScsiInquiryProbe.ApplyUnitSerial(
                device,
                new byte[] { 0, 0x80, 0, 3, (byte)'N', (byte)'E', (byte)'W' });
            ScsiInquiryProbe.ApplyUnitSerial(device, new byte[3]                 );
            ScsiInquiryProbe.ApplyUnitSerial(device, new byte[] { 0, 0x80, 0, 0 });

            Assert.AreEqual("ABC123", device.SerialNumber);
        }

        /// <summary>
        /// Verifies that SCSI device identifier reads ascii and binary descriptors.
        /// </summary>
        [TestMethod]
        public void ScsiDeviceIdentifierReadsAsciiAndBinaryDescriptors()
        {
            // Arrange
            var asciiPage = new byte[16];

            asciiPage[1] = 0x83;
            asciiPage[3] = 12;
            asciiPage[4] = 1;
            asciiPage[5] = 3;
            asciiPage[7] = 8;

            Encoding.ASCII.GetBytes("ID-12345").CopyTo(asciiPage, 8);

            var asciiDevice = new StorageDevice();

            // Act
            ScsiInquiryProbe.ApplyDeviceIdentifier(asciiDevice, asciiPage);

            // Assert
            Assert.AreEqual("ID-12345", asciiDevice.Scsi.DeviceIdentifier);

            var binaryPage = new byte[11];

            binaryPage[3]  = 7;
            binaryPage[4]  = 2;
            binaryPage[5]  = 8;
            binaryPage[7]  = 3;
            binaryPage[8]  = 0x01;
            binaryPage[9]  = 0xA2;
            binaryPage[10] = 0xFF;

            var binaryDevice = new StorageDevice();

            ScsiInquiryProbe.ApplyDeviceIdentifier(binaryDevice, binaryPage);

            Assert.AreEqual("01A2FF", binaryDevice.Scsi.DeviceIdentifier);
        }

        /// <summary>
        /// Verifies that SCSI device identifier skips unsupported and malformed descriptors.
        /// </summary>
        [TestMethod]
        public void ScsiDeviceIdentifierSkipsUnsupportedAndMalformedDescriptors()
        {
            // Arrange
            var unsupported = new byte[12];

            unsupported[3] = 8;
            unsupported[4] = 1;
            unsupported[5] = 1;
            unsupported[7] = 4;

            Encoding.ASCII.GetBytes("NONE").CopyTo(unsupported, 8);

            var device = new StorageDevice();

            ScsiInquiryProbe.ApplyDeviceIdentifier(device, unsupported                           );
            ScsiInquiryProbe.ApplyDeviceIdentifier(device, new byte[] { 0, 0, 0, 8, 1, 3, 0, 20 });
            ScsiInquiryProbe.ApplyDeviceIdentifier(device, new byte[7]                           );

            // Act
            ScsiInquiryProbe.ApplyDeviceIdentifier(null  , unsupported                           );

            // Assert
            Assert.AreEqual(string.Empty, device.Scsi.DeviceIdentifier);
        }

        /// <summary>
        /// Verifies that SMART page parser combines data thresholds and cached thresholds.
        /// </summary>
        [TestMethod]
        public void SmartPageParserCombinesDataThresholdsAndCachedThresholds()
        {
            // Arrange
            var data       = new byte[512];
            var thresholds = new byte[512];

            WriteSmartAttribute(data, 2 , 0x05, 0x1234, 99, 88, 0x060504030201UL);
            WriteSmartAttribute(data, 14, 0xC2, 0x0001, 70, 60, 35              );

            thresholds[2] = 0x05;
            thresholds[3] = 10;

            var cached = new Dictionary<byte, byte>
            {
                [0xC2] = 45,
                [0x05] = 99,
            };

            // Act
            var parsed = SmartProbe.ParseSmartPages(data, thresholds, cached);

            // Assert
            Assert.AreEqual(2, parsed.Count);

            var reallocated = parsed.Single(item => item.ID == 0x05);

            Assert.AreEqual((ushort)0x1234  , reallocated.StatusFlags                              );
            Assert.AreEqual((byte)99        , reallocated.CurrentValue                             );
            Assert.AreEqual((byte)88        , reallocated.WorstValue                               );
            Assert.AreEqual(0x060504030201UL, reallocated.RawValue                                 );
            Assert.AreEqual((byte)10        , reallocated.ThresholdValue                           );
            Assert.AreEqual((byte)45        , parsed.Single(item => item.ID == 0xC2).ThresholdValue);
        }

        /// <summary>
        /// Verifies that SMART page parser handles missing and short pages.
        /// </summary>
        [TestMethod]
        public void SmartPageParserHandlesMissingAndShortPages()
        {
            // Act and assert
            Assert.AreEqual(0, SmartProbe.ParseSmartPages(null, null).Count                  );
            Assert.AreEqual(0, SmartProbe.ParseSmartPages(new byte[361], new byte[512]).Count);

            var data = new byte[512];

            WriteSmartAttribute(data, 2, 0x09, 0, 100, 100, 1234);

            var parsed = SmartProbe.ParseSmartPages(data, new byte[361]);

            Assert.AreEqual(1      , parsed.Count            );
            Assert.AreEqual((byte)0, parsed[0].ThresholdValue);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create SCSI inquiry.
        /// </summary>
        /// <param name="peripheralType">The peripheral type used by the operation.</param>
        /// <param name="removable">The removable used by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="product">The product used by the operation.</param>
        /// <param name="revision">The revision used by the operation.</param>
        /// <returns>The newly created SCSI inquiry entries.</returns>
        private static byte[] CreateScsiInquiry(
            byte peripheralType,
            bool removable,
            string vendor,
            string product,
            string revision)
        {
            var data = new byte[96];

            data[0] = peripheralType;
            data[1] = removable ? (byte)0x80 : (byte)0;

            StorageTestData.WriteFixedAscii(data, 8 , 8 , vendor  );
            StorageTestData.WriteFixedAscii(data, 16, 16, product );
            StorageTestData.WriteFixedAscii(data, 32, 4 , revision);

            return data;
        }

        /// <summary>
        /// Verifies that write SMART attribute.
        /// </summary>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="worst">The worst used by the operation.</param>
        /// <param name="raw">The raw used by the operation.</param>
        private static void WriteSmartAttribute(
            byte[] page,
            int offset,
            byte id,
            ushort flags,
            byte current,
            byte worst,
            ulong raw)
        {
            page[offset] = id;

            ByteArrayExtensions.WriteUInt16LittleEndian(page, offset + 1, flags);

            page[offset + 3] = current;
            page[offset + 4] = worst;

            ByteArrayExtensions.WriteUInt48LittleEndian(page, offset + 5, raw);
        }

        #endregion
    }
}
