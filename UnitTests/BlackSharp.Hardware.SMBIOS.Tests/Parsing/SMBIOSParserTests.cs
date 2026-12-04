// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Parsing;
using static BlackSharp.Hardware.SMBIOS.Tests.TestSupport.SMBIOSTestData;

namespace BlackSharp.Hardware.SMBIOS.Tests.Parsing
{
    /// <summary>
    /// Verifies the behavior of SMBIOS parser.
    /// </summary>
    [TestClass]
    public class SMBIOSParserTests
    {
        #region Public

        /// <summary>
        /// Verifies parsing of a legacy SMBIOS type 20 memory-device mapping structure.
        /// </summary>
        [TestMethod]
        public void ParseRawSMBIOSData_ParsesLegacySMBIOS20Baseboard()
        {
            // Arrange
            var baseboard = CreateStructure(
                new byte[] { 2, 8, 0x34, 0x12, 1, 2, 3, 4 },
                "Legacy Manufacturer",
                "Legacy Board",
                "1.0",
                "SERIAL");
            var rawData = CreateRawSMBIOSData(2, 0, 0x20, true, baseboard, CreateEndOfTable());

            // Act
            var data = SMBIOSParser.ParseRawSMBIOSData(rawData);

            // Assert
            Assert.AreEqual(new SMBIOSVersion(2, 0), data.Version);

            Assert.IsTrue(data.Version.IsLegacy);
            Assert.IsTrue(data.Used20CallingMethod);

            Assert.AreEqual((byte)0x20, data.DMIRevision     );
            Assert.AreEqual(2         , data.Structures.Count);

            Assert.IsNotNull(data.PrimaryBaseboard);

            Assert.AreEqual("Legacy Manufacturer", data.PrimaryBaseboard.Manufacturer);
            Assert.AreEqual("Legacy Board"       , data.PrimaryBaseboard.ProductName );
            Assert.AreEqual("1.0"                , data.PrimaryBaseboard.Version     );
            Assert.AreEqual("SERIAL"             , data.PrimaryBaseboard.SerialNumber);
            Assert.AreEqual(string.Empty         , data.PrimaryBaseboard.AssetTag    );
        }

        /// <summary>
        /// Verifies that parses current baseboard fields and contained handles.
        /// </summary>
        [TestMethod]
        public void ParseRawSMBIOSData_ParsesCurrentBaseboardFieldsAndContainedHandles()
        {
            // Arrange
            var formattedData = new byte[]
            {
                2, 0x13, 0x78, 0x56,
                1, 2, 3, 4, 5,
                (byte)SMBIOSBaseboardFeatureFlags.HostingBoard,
                6,
                0x11, 0x22,
                (byte)SMBIOSBaseboardType.Motherboard,
                2,
                0x00, 0x10,
                0x00, 0x20,
            };

            var baseboard = CreateStructure(
                formattedData,
                "München Systems",
                "Product",
                "Version",
                "Serial",
                "Asset",
                "Location");
            var rawData = CreateRawSMBIOSData(3, 9, 0, false, baseboard, CreateEndOfTable());

            // Act
            var data   = SMBIOSParser.ParseRawSMBIOSData(rawData);
            var result = data.PrimaryBaseboard;

            // Assert
            Assert.AreEqual(new SMBIOSVersion(3, 9), data.Version);

            Assert.IsFalse(data.Version.IsLegacy);
            Assert.IsFalse(data.Used20CallingMethod);

            Assert.IsNotNull(result);

            Assert.IsTrue(result.IsHostingBoard);

            Assert.AreEqual("München Systems"              , result.Manufacturer     );
            Assert.AreEqual("Asset"                        , result.AssetTag         );
            Assert.AreEqual("Location"                     , result.LocationInChassis);
            Assert.AreEqual((ushort)0x2211                 , result.ChassisHandle    );
            Assert.AreEqual(SMBIOSBaseboardType.Motherboard, result.BoardType        );
            CollectionAssert.AreEqual(new ushort[] { 0x1000, 0x2000 }, result.ContainedObjectHandles.ToArray());
        }

        /// <summary>
        /// Verifies that keeps unknown and OEM structures accessible.
        /// </summary>
        [TestMethod]
        public void ParseRawSMBIOSData_KeepsUnknownAndOEMStructuresAccessible()
        {
            // Arrange
            var unknown = CreateStructure(new byte[] { 200, 5, 0xAA, 0x55, 0x7F });
            var rawData = CreateRawSMBIOSData(3, 9, 0, false, unknown, CreateEndOfTable());

            // Act
            var data      = SMBIOSParser.ParseRawSMBIOSData(rawData);
            var structure = data.Structures[0];

            // Assert
            Assert.AreEqual((byte)200               , structure.Type         );
            Assert.AreEqual((SMBIOSStructureType)200, structure.StructureType);
            Assert.AreEqual((ushort)0x55AA          , structure.Handle       );
            Assert.AreEqual((byte)0x7F              , structure.ReadByte(4)  );
        }

        /// <summary>
        /// Verifies that decoded fields respect legacy structure length.
        /// </summary>
        [TestMethod]
        public void DecodedFieldsRespectLegacyStructureLength()
        {
            // Arrange
            var system = CreateStructure(
                new byte[] { 1, 8, 0x34, 0x12, 1, 2, 3, 4 },
                "Vendor",
                "Product",
                "Version",
                "Serial");
            var rawData = CreateRawSMBIOSData(2, 0, 0x20, true, system, CreateEndOfTable());

            var data = SMBIOSParser.ParseRawSMBIOSData(rawData);

            // Act
            var fields = data.Structures[0].GetFields(data.Version);

            // Assert
            Assert.IsTrue(fields.Any(field => field.Name == "Manufacturer"));
            Assert.IsTrue(fields.Any(field => field.Name == "Product Name"));

            Assert.IsFalse(fields.Any(field => field.Name == "UUID"));
            Assert.IsFalse(fields.Any(field => field.Name == "SKU Number"));
        }

        /// <summary>
        /// Verifies decoding of SMBIOS type 35 management-device and string-property structures.
        /// </summary>
        [TestMethod]
        public void DecodesSMBIOS35FirmwareInventoryAndStringPropertyStructures()
        {
            // Arrange
            var firmwareInventory = CreateStructure(
                new byte[]
                {
                    45, 0x18, 0x45, 0x00,
                    1, 2, 1, 3, 1, 4, 5, 6,
                    0x78, 0x56, 0x34, 0x12, 0, 0, 0, 0,
                    0x03, 0x00,
                    0x04,
                    0,
                },
                "BMC Firmware",
                "1.2.3",
                "FWID",
                "2026-07-07T00:00:00Z",
                "Vendor",
                "1.0.0");
            var stringProperty = CreateStructure(
                new byte[]
                {
                    46, 9, 0x46, 0x00,
                    1, 0,
                    1,
                    0x45, 0x00,
                },
                "PciRoot(0x0)/Pci(0x1F,0x0)");
            var rawData = CreateRawSMBIOSData(3, 5, 0, false, firmwareInventory, stringProperty, CreateEndOfTable());

            var data           = SMBIOSParser.ParseRawSMBIOSData(rawData);
            var firmwareFields = data.Structures[0].GetFields(data.Version);

            // Act
            var propertyFields = data.Structures[1].GetFields(data.Version);

            // Assert
            Assert.IsTrue(firmwareFields.Any(field => field.Name == "Firmware Component Name" && field.Value == "BMC Firmware"));
            Assert.IsTrue(firmwareFields.Any(field => field.Name == "Image Size" && field.RawValue == "78 56 34 12 00 00 00 00"));
            Assert.IsTrue(propertyFields.Any(field => field.Name == "String Property ID"));
            Assert.IsTrue(propertyFields.Any(field => field.Name == "Parent Handle" && field.Value == "0x0045"));
        }

        /// <summary>
        /// Verifies that decodes variable onboard devices information structure.
        /// </summary>
        [TestMethod]
        public void DecodesVariableOnboardDevicesInformationStructure()
        {
            // Arrange
            var onboardDevices = CreateStructure(
                new byte[]
                {
                    10, 8, 0x10, 0x00,
                    0x83, 1,
                    0x85, 2,
                },
                "Integrated Video",
                "Integrated Ethernet");
            var rawData = CreateRawSMBIOSData(2, 0, 0x20, true, onboardDevices, CreateEndOfTable());

            var data = SMBIOSParser.ParseRawSMBIOSData(rawData);

            // Act
            var fields = data.Structures[0].GetFields(data.Version);

            // Assert
            Assert.IsTrue(fields.Any(field => field.Name == "Device Count" && field.Value == "2"));
            Assert.IsTrue(fields.Any(field => field.Name == "Device[0].TypeAndStatus" && field.RawValue == "0x83"));
            Assert.IsTrue(fields.Any(field => field.Name == "Device[0].Description" && field.Value == "Integrated Video"));
            Assert.IsTrue(fields.Any(field => field.Name == "Device[1].Description" && field.Value == "Integrated Ethernet"));
        }

        /// <summary>
        /// Verifies that keeps boot integrity services entry point payload together.
        /// </summary>
        [TestMethod]
        public void KeepsBootIntegrityServicesEntryPointPayloadTogether()
        {
            // Arrange
            var bisEntryPoint = CreateStructure(
                new byte[]
                {
                    31, 8, 0x31, 0x00,
                    0xDE, 0xAD, 0xBE, 0xEF,
                });
            var rawData = CreateRawSMBIOSData(2, 3, 0, false, bisEntryPoint, CreateEndOfTable());

            var data = SMBIOSParser.ParseRawSMBIOSData(rawData);

            // Act
            var fields = data.Structures[0].GetFields(data.Version);

            // Assert
            Assert.IsTrue(fields.Any(field => field.Name == "BIS Entry Point Data" && field.RawValue == "DE AD BE EF"));

            Assert.IsFalse(fields.Any(field => field.Name.StartsWith("FormattedData[", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies SMBIOS 2.2 field decoding only for supported table versions.
        /// </summary>
        [TestMethod]
        public void DecodesSMBIOS22FieldsOnlyForSupportedVersions()
        {
            // Arrange
            var portableBattery = CreateStructure(
                new byte[]
                {
                    22, 0x1A, 0x22, 0x00,
                    1, 2, 3, 4, 5,
                    0x06,
                    0x34, 0x12,
                    0x78, 0x56,
                    6,
                    1,
                    0xCD, 0xAB,
                    0x21, 0x43,
                    7,
                    10,
                    0x12, 0x34, 0x56, 0x78,
                },
                "Battery Bay",
                "Battery Vendor",
                "2026-01-01",
                "SERIAL",
                "Battery",
                "1.1",
                "LION");
            var systemReset = CreateStructure(
                new byte[]
                {
                    23, 0x0D, 0x23, 0x00,
                    0x21,
                    1, 0,
                    2, 0,
                    3, 0,
                    4, 0,
                });

            var legacyData = SMBIOSParser.ParseRawSMBIOSData(
                CreateRawSMBIOSData(2, 1, 0, false, portableBattery, systemReset, CreateEndOfTable()));
            var currentData = SMBIOSParser.ParseRawSMBIOSData(
                CreateRawSMBIOSData(2, 2, 0, false, portableBattery, systemReset, CreateEndOfTable()));

            // Act
            var legacyBatteryFields  = legacyData.Structures[0].GetFields(legacyData.Version);
            var currentBatteryFields = currentData.Structures[0].GetFields(currentData.Version);
            var legacyResetFields    = legacyData.Structures[1].GetFields(legacyData.Version);
            var currentResetFields   = currentData.Structures[1].GetFields(currentData.Version);

            // Assert
            Assert.IsTrue(legacyBatteryFields.Any(field => field.InvariantName == "Location"));

            Assert.IsFalse(legacyBatteryFields.Any(field => field.InvariantName == "SBDS Serial Number"));

            Assert.IsTrue(legacyBatteryFields.Any(field => field.InvariantName == "FormattedData[0x10]"));

            var sbdsSerialNumber = currentBatteryFields.Single(field => field.InvariantName == "SBDS Serial Number");

            Assert.AreEqual(new SMBIOSVersion(2, 2), sbdsSerialNumber.MinimumVersion);
            Assert.AreEqual("CD AB"                , sbdsSerialNumber.RawValue      );

            Assert.IsFalse(legacyResetFields.Any(field => field.InvariantName == "Capabilities"));

            Assert.IsTrue(currentResetFields.Any(field => field.InvariantName == "Capabilities"));
        }

        /// <summary>
        /// Verifies decoding of SMBIOS 3.8 AArch64 processor-specific data.
        /// </summary>
        [TestMethod]
        public void DecodesSMBIOS38AArch64ProcessorSpecificData()
        {
            // Arrange
            var formattedData = new byte[0xB8];

            formattedData[0x00] = 44;
            formattedData[0x01] = (byte)formattedData.Length;
            formattedData[0x02] = 0x44;
            formattedData[0x04] = 0x04;
            formattedData[0x06] = 0xB0;
            formattedData[0x07] = (byte)SMBIOSProcessorArchitectureType.AArch64;
            formattedData[0x09] = 0x01;
            formattedData[0x0A] = 0xB0;
            formattedData[0x0C] = 0x3B;
            formattedData[0x0D] = 0x04;
            formattedData[0x0E] = (byte)SMBIOSAArch64ProcessorSpecificDataSubtype.ArchitectureData;
            formattedData[0x10] = 0x01;
            formattedData[0x12] = 0xA8;

            for (int index = 0; index < 8; ++index)
            {
                formattedData[0x18 + index] = (byte)(index + 1);
            }

            var processorAdditionalInformation = CreateStructure(formattedData);
            var data = SMBIOSParser.ParseRawSMBIOSData(
                CreateRawSMBIOSData(3, 8, 0, false, processorAdditionalInformation, CreateEndOfTable()));

            // Act
            var fields = data.Structures[0].GetFields(data.Version);

            // Assert
            var register = fields.Single(field => field.InvariantName == "ID_AA64AFR0_EL1");

            Assert.AreEqual(new SMBIOSVersion(3, 8)  , register.MinimumVersion);
            Assert.AreEqual("01 02 03 04 05 06 07 08", register.RawValue      );

            Assert.IsTrue(fields.Any(field => field.Offset == 0x0C && field.InvariantName == "Vendor ID"));

            Assert.IsFalse(fields.Any(field => field.InvariantName == "FormattedData[0x18]"));
        }

        /// <summary>
        /// Verifies decoding of SMBIOS 3.9 x64 processor use-condition data.
        /// </summary>
        [TestMethod]
        public void DecodesSMBIOS39X64ProcessorUseConditionData()
        {
            // Arrange
            var processorAdditionalInformation = CreateStructure(
                new byte[]
                {
                    44, 0x10, 0x44, 0x00,
                    0x04, 0x00,
                    8,
                    (byte)SMBIOSProcessorArchitectureType.X64,
                    (byte)SMBIOSX64ProcessorSpecificDataBlockIdentifier.ProcessorUseConditionData,
                    8,
                    0x00, 0x01,
                    0x01, 0x01, 0x00, 0x00,
                });
            var legacyData = SMBIOSParser.ParseRawSMBIOSData(
                CreateRawSMBIOSData(3, 8, 0, false, processorAdditionalInformation, CreateEndOfTable()));
            var currentData = SMBIOSParser.ParseRawSMBIOSData(
                CreateRawSMBIOSData(3, 9, 0, false, processorAdditionalInformation, CreateEndOfTable()));

            // Act
            var legacyFields  = legacyData.Structures[0].GetFields(legacyData.Version);
            var currentFields = currentData.Structures[0].GetFields(currentData.Version);

            // Assert
            Assert.IsTrue(legacyFields.Any(field => field.InvariantName == "FormattedData[0x08]"));

            var attributes = currentFields.Single(field => field.Offset == 0x0C && field.InvariantName == "Attributes");

            Assert.AreEqual(new SMBIOSVersion(3, 9), attributes.MinimumVersion);
            Assert.AreEqual("01 01 00 00"          , attributes.RawValue      );

            Assert.IsFalse(currentFields.Any(field => field.InvariantName == "FormattedData[0x08]"));
        }

        /// <summary>
        /// Verifies that rejects truncated structure table.
        /// </summary>
        [TestMethod]
        public void RejectsTruncatedStructureTable()
        {
            // Act
            var rawData = CreateRawSMBIOSData(2, 1, 0, false, new byte[] { 2, 8, 0, 0, 1, 2 });

            // Assert
            Assert.IsFalse(SMBIOSParser.TryParseRawSMBIOSData(rawData, out _));
        }

        #endregion
    }
}
