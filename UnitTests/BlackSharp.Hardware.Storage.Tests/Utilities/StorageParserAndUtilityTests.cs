// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Utilities
{
    /// <summary>
    /// Verifies the behavior of storage parser and utility.
    /// </summary>
    [TestClass]
    public sealed class StorageParserAndUtilityTests
    {
        #region Public

        /// <summary>
        /// Verifies that string utilities clean storage text.
        /// </summary>
        [TestMethod]
        public void StringUtilitiesCleanStorageText()
        {
            // Act and assert
            Assert.AreEqual("NVMe Drive", StringUtilities.FirstNonEmpty(null, " \0 ", " NVMe Drive ")    );
            Assert.AreEqual(string.Empty, StringUtilities.FirstNonEmpty(null, " ")                       );
            Assert.AreEqual("Disk"      , StringUtilities.TrimNullPadding(" \0Disk\0\n ")                );
            Assert.AreEqual("ABC"       , StringUtilities.DecodeASCII(Encoding.ASCII.GetBytes(" ABC\0 ")));
            Assert.AreEqual(string.Empty, StringUtilities.DecodeASCII(null)                              );
        }

        /// <summary>
        /// Verifies that ATA string decoder swaps words and rejects invalid ranges.
        /// </summary>
        [TestMethod]
        public void AtaStringDecoderSwapsWordsAndRejectsInvalidRanges()
        {
            // Arrange
            var identify = new byte[32];

            var encoded = Encoding.ASCII.GetBytes("ETTSN MV e");

            // Act
            Buffer.BlockCopy(encoded, 0, identify, 4, encoded.Length);

            // Assert
            Assert.AreEqual("TEST NVMe" , AtaStringDecoder.ReadWordSwappedString(identify, 2, 5) );
            Assert.AreEqual(string.Empty, AtaStringDecoder.ReadWordSwappedString(null, 0, 1)     );
            Assert.AreEqual(string.Empty, AtaStringDecoder.ReadWordSwappedString(identify, -1, 1));
            Assert.AreEqual(string.Empty, AtaStringDecoder.ReadWordSwappedString(identify, 15, 2));
        }

        /// <summary>
        /// Verifies that vendor ID parser handles PCI sd USB and malformed identifiers.
        /// </summary>
        [TestMethod]
        public void VendorIDParserHandlesPciSdUsbAndMalformedIdentifiers()
        {
            // Act and assert
            Assert.IsTrue(VendorIDParser.TryParse(
                @"PCI\VEN_8086&DEV_1234&REV_0A",
                out var vendor,
                out var device,
                out var revision,
                out var usb));

            Assert.AreEqual((ushort)0x8086, vendor  );
            Assert.AreEqual((ushort)0x1234, device  );
            Assert.AreEqual((ushort)0x0A  , revision);

            Assert.IsFalse(usb);

            Assert.IsTrue(VendorIDParser.TryParse(@"USB\VID_152D&PID_0583&REV_0201", out vendor, out device, out revision, out usb));

            Assert.AreEqual((ushort)0x152D, vendor  );
            Assert.AreEqual((ushort)0x0583, device  );
            Assert.AreEqual((ushort)0x02  , revision);

            Assert.IsTrue(usb);

            Assert.IsTrue(VendorIDParser.TryParse(@"SD\VID_1234&PID_ABCD", out vendor, out device, out revision, out usb));

            Assert.AreEqual((ushort)0x1234, vendor);
            Assert.AreEqual((ushort)0xABCD, device);

            Assert.IsNull(revision);

            Assert.IsFalse(usb);

            Assert.IsFalse(VendorIDParser.TryParse(null, out _, out _, out _, out _));
            Assert.IsFalse(VendorIDParser.TryParse("PCI\\VEN_BAD", out _, out _, out _, out _));
            Assert.IsFalse(VendorIDParser.TryParse("ACPI\\PNP0A08", out _, out _, out _, out _));
        }

        /// <summary>
        /// Verifies that NVMe namespace parser reads capacity and formatted lba size.
        /// </summary>
        [TestMethod]
        public void NvmeNamespaceParserReadsCapacityAndFormattedLbaSize()
        {
            // Arrange
            var device = new StorageDevice();
            var data   = new byte[136];

            data.WriteUInt64LittleEndian(0 , 1000);
            data.WriteUInt64LittleEndian(8 , 900 );
            data.WriteUInt64LittleEndian(16, 700 );

            data[ 25] =  1;
            data[ 26] =  1;
            data[132] = 16;
            data[134] = 12;

            // Act
            NvmeNamespaceParser.ApplyNamespaceData(device, data);

            // Assert
            Assert.AreEqual((ulong)1000, device.Nvme.NamespaceSize             );
            Assert.AreEqual((ulong)900 , device.Nvme.NamespaceCapacity         );
            Assert.AreEqual((ulong)700 , device.Nvme.NamespaceUtilization      );
            Assert.AreEqual((uint)1    , device.Nvme.NamespaceFormattedLbaIndex);
            Assert.AreEqual((uint)4096 , device.Nvme.NamespaceLbaDataSize      );

            NvmeNamespaceParser.ApplyNamespaceData(device, new byte[127]);

            Assert.AreEqual((ulong)1000, device.Nvme.NamespaceSize);

            NvmeNamespaceParser.ApplyNamespaceData(null  , data);
            NvmeNamespaceParser.ApplyNamespaceData(device, null);
        }

        /// <summary>
        /// Verifies that the namespace parser rejects an invalid LBA exponent or a missing format.
        /// </summary>
        /// <param name="exponent">The invalid LBA data size exponent.</param>
        [TestMethod]
        [DataRow((byte)0)]
        [DataRow((byte)8)]
        [DataRow((byte)32)]
        public void NvmeNamespaceParserIgnoresInvalidLbaExponentAndMissingDescriptor(byte exponent)
        {
            // Arrange
            var device = new StorageDevice();
            var data   = new byte[132];

            data[ 26] = 0;
            data[130] = exponent;
            device.Nvme.NamespaceLbaDataSize = 4096;

            // Act
            NvmeNamespaceParser.ApplyNamespaceData(device, data);

            // Assert
            Assert.IsNull(device.Nvme.NamespaceLbaDataSize);

            // Arrange
            data[26] = 1;
            device.Nvme.NamespaceLbaDataSize = 4096;

            // Act
            NvmeNamespaceParser.ApplyNamespaceData(device, data);

            // Assert
            Assert.AreEqual((uint)1, device.Nvme.NamespaceFormattedLbaIndex);

            Assert.IsNull(device.Nvme.NamespaceLbaDataSize);
        }

        /// <summary>
        /// Verifies that the parser reads an extended format index when the namespace reports more than 16 formats.
        /// </summary>
        /// <param name="lastCommonIndex">The highest common format index reported in the Identify Namespace page.</param>
        /// <param name="uniqueFormats">The reported number of formats with unique attributes.</param>
        /// <param name="flbas">The raw Formatted LBA Size byte.</param>
        /// <param name="expectedIndex">The decoded format index.</param>
        /// <param name="completeDescriptor">Whether the reply contains the complete selected descriptor.</param>
        [TestMethod]
        [DataRow(31, 0, 0x31, 17, true)]
        [DataRow(63, 0, 0x6F, 63, true)]
        [DataRow(15, 0, 0x31, 1, true)]
        [DataRow(31, 0, 0x31, 17, false)]
        [DataRow(15, 16, 0x31, 17, true)]
        [DataRow(0, 0, 0x01, 1, true)]
        public void NvmeNamespaceParserUsesExtendedFormatIndex(int lastCommonIndex, int uniqueFormats, int flbas,
            int expectedIndex, bool completeDescriptor)
        {
            // Arrange
            int descriptorOffset = 128 + expectedIndex * 4;
            var data             = new byte[descriptorOffset + (completeDescriptor ? 4 : 3)];
            var device           = new StorageDevice();

            data[25]  = (byte)lastCommonIndex;
            data[26]  = (byte)flbas;
            data[82]  = (byte)uniqueFormats;
            data[134] = 9;
            data[descriptorOffset + 2] = 12;

            device.Nvme.NamespaceLbaDataSize = 1024;

            // Act
            NvmeNamespaceParser.ApplyNamespaceData(device, data);

            // Assert
            Assert.AreEqual((uint)expectedIndex, device.Nvme.NamespaceFormattedLbaIndex);
            Assert.AreEqual(completeDescriptor && expectedIndex <= lastCommonIndex ? (uint?)4096 : null, device.Nvme.NamespaceLbaDataSize);
        }

        /// <summary>
        /// Verifies that NVMe SMART log parser builds complete telemetry attribute set.
        /// </summary>
        [TestMethod]
        public void NvmeSmartLogParserBuildsCompleteTelemetryAttributeSet()
        {
            // Arrange
            var device = new StorageDevice
            {
                SmartAttributeProfile = SmartAttributeProfile.NVMe,
            };

            var log = StorageTestData.CreateNvmeSmartLog(
                criticalWarning: 1,
                availableSpare: 9,
                spareThreshold: 10,
                percentageUsed: 20);

            // Act
            NvmeSmartLogParser.Apply(device, log);

            // Assert
            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual(29, device.SmartAttributes.Count);

            AssertAttribute(device, 0xE0, 1        , 1 , 0 );
            AssertAttribute(device, 0xE1, 303      , 0 , 0 );
            AssertAttribute(device, 0xE2, 9        , 9 , 10);
            AssertAttribute(device, 0xE3, 10       , 10, 0 );
            AssertAttribute(device, 0xE4, 20       , 20, 0 );
            AssertAttribute(device, 0xE5, 2_097_152, 0 , 0 );
            AssertAttribute(device, 0xE6, 1_048_576, 0 , 0 );
            AssertAttribute(device, 0xEA, 17       , 0 , 0 );
            AssertAttribute(device, 0xEB, 482      , 0 , 0 );
            AssertAttribute(device, 0xF1, 305      , 0 , 0 );

            Assert.AreEqual(30                 , device.Temperature );
            Assert.AreEqual(80                 , device.Health      );
            Assert.AreEqual(1_073_741_824_000UL, device.HostReads   );
            Assert.AreEqual(536_870_912_000UL  , device.HostWrites  );
            Assert.AreEqual((ulong)17          , device.PowerOnCount);
            Assert.AreEqual((ulong)482         , device.PowerOnHours);
        }

        /// <summary>
        /// Verifies that the NVMe SMART log parser rejects short input and preserves its state.
        /// </summary>
        [TestMethod]
        public void NvmeSmartLogParserRejectsShortInputWithoutChangingState()
        {
            // Arrange
            var device = new StorageDevice
            {
                SupportsSmart = false,
                SmartAttributes = new List<SmartAttributeEntry>
                {
                    new SmartAttributeEntry { ID = 1 },
                },
            };

            NvmeSmartLogParser.ApplySmartLog(device, new byte[191]);
            NvmeSmartLogParser.ApplySmartLog(device, null         );

            // Act
            NvmeSmartLogParser.ApplySmartLog(null  , new byte[512]);

            // Assert
            Assert.IsFalse(device.SupportsSmart);

            Assert.AreEqual(1, device.SmartAttributes.Count);
        }

        /// <summary>
        /// Verifies that bridge classifier and setup detector handle known USB families.
        /// </summary>
        [TestMethod]
        public void BridgeClassifierAndSetupDetectorHandleKnownUsbFamilies()
        {
            // Arrange
            var jmicron = new StorageDevice();

            jmicron.Controller.Service  = ControllerServiceNames.UaspStor;
            jmicron.Controller.VendorID = VendorIDConstants.JMicron;
            jmicron.Controller.DeviceID = UsbNvmeBridgeProductIDConstants.JMicronJms583;

            UsbBridgeClassifier.Apply(jmicron);

            // Act
            UsbNvmeSetupModeDetector.Apply(jmicron);

            // Assert
            Assert.IsTrue(jmicron.Usb.IsMassStorageLike);

            Assert.AreEqual(UsbMassStorageProtocolNames.Uasp        , jmicron.Usb.MassStorageProtocolName);
            Assert.AreEqual(UsbBridgeFamilyNames.JMicron            , jmicron.Usb.BridgeFamily           );
            Assert.AreEqual(UsbBridgeFamilyNames.JMicron            , jmicron.VendorName                 );
            Assert.AreEqual(UsbNvmeSetupModeNames.JMicronPassThrough, jmicron.Usb.NvmeSetupMode          );

            Assert.IsTrue(UsbBridgeClassifier.IsNvmeBridge(jmicron));

            Assert.IsFalse(UsbBridgeClassifier.IsUsbSatCapableBridge(jmicron));

            var genericSat = new StorageDevice();

            genericSat.Controller.Service = ControllerServiceNames.UsbStor;

            UsbBridgeClassifier.Apply(genericSat);
            UsbNvmeSetupModeDetector.Apply(genericSat);

            Assert.AreEqual(UsbMassStorageProtocolNames.Bot, genericSat.Usb.MassStorageProtocolName);

            Assert.IsFalse(UsbBridgeClassifier.IsNvmeBridge(genericSat));

            Assert.IsTrue(UsbBridgeClassifier.IsUsbSatCapableBridge(genericSat));
        }

        /// <summary>
        /// Verifies that bridge inquiry heuristics fill vendor and controller kind.
        /// </summary>
        [TestMethod]
        public void BridgeInquiryHeuristicsFillVendorAndControllerKind()
        {
            // Arrange
            var device = new StorageDevice
            {
                VendorName  = "Standard vendor",
                ProductName = "External Disk",
            };

            device.Usb.BridgeFamily            = UsbBridgeFamilyNames.Asmedia;
            device.Usb.MassStorageProtocolName = UsbMassStorageProtocolNames.Uasp;

            // Act
            UsbBridgeClassifier.ApplyInquiryHeuristics(device);

            // Assert
            Assert.AreEqual(UsbBridgeFamilyNames.Asmedia, device.VendorName);

            StringAssert.Contains(device.Controller.Kind, "USB"                       );
            StringAssert.Contains(device.Controller.Kind, UsbBridgeFamilyNames.Asmedia);
        }

        /// <summary>
        /// Verifies that storage path and structure helpers round trip native values.
        /// </summary>
        [TestMethod]
        public void StoragePathAndStructureHelpersRoundTripNativeValues()
        {
            // Act and assert
            Assert.AreEqual(@"\\.\SCSI7:", StoragePathBuilder.BuildScsiPortPath(7));

            var value = new STORAGE_DEVICE_NUMBER
            {
                DeviceType      = 7,
                DeviceNumber    = 42,
                PartitionNumber = 3,
            };

            var bytes     = MarshalExtensions.GetBytes(value);
            var roundTrip = MarshalExtensions.FromBytes<STORAGE_DEVICE_NUMBER>(bytes);

            Assert.AreEqual(12      , bytes.Length             );
            Assert.AreEqual((uint)7 , roundTrip.DeviceType     );
            Assert.AreEqual((uint)42, roundTrip.DeviceNumber   );
            Assert.AreEqual((uint)3 , roundTrip.PartitionNumber);
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts attribute.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="threshold">The threshold used by the operation.</param>
        private static void AssertAttribute(StorageDevice device, byte id, ulong raw, byte current, byte threshold)
        {
            var attribute = device.SmartAttributes.Single(item => item.ID == id);

            Assert.AreEqual(raw      , attribute.RawValue      );
            Assert.AreEqual(current  , attribute.CurrentValue  );
            Assert.AreEqual(threshold, attribute.ThresholdValue);
        }

        #endregion
    }
}
