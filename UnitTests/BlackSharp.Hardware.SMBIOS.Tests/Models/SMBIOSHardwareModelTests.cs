// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Parsing;
using BlackSharp.Hardware.SMBIOS.Provider;
using BlackSharp.Hardware.SMBIOS.Reader;
using System.Globalization;
using static BlackSharp.Hardware.SMBIOS.Tests.TestSupport.SMBIOSTestData;

namespace BlackSharp.Hardware.SMBIOS.Tests.Models
{
    /// <summary>
    /// Verifies SMBIOS hardware projection, information metadata and provider behavior.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class SMBIOSHardwareModelTests
    {
        #region Public

        /// <summary>
        /// Verifies that parsed data is projected into root and structure hardware models.
        /// </summary>
        [TestMethod]
        public void HardwareProjectsRootAndStructureInformation()
        {
            // Act and assert
            var data     = CreateSampleData();
            var hardware = new SMBIOSHardware(data);

            Assert.AreEqual("SMBIOS"             , hardware.ID               );
            Assert.AreEqual("SMBIOS"             , hardware.Name             );
            Assert.AreEqual(HardwareType.Firmware, hardware.HardwareType     );
            Assert.AreEqual("Firmware Vendor"    , hardware.Manufacturer     );
            Assert.AreEqual("DSP0134 3.9"        , hardware.Model            );
            Assert.AreEqual(string.Empty         , hardware.SerialNumber     );
            Assert.AreEqual(0                    , hardware.Sensors.Count    );
            Assert.AreEqual(0                    , hardware.Controls.Count   );
            Assert.AreEqual(data.Structures.Count, hardware.SubHardware.Count);

            var information = hardware.Information;

            Assert.AreEqual(6, information.Count);

            Assert.IsTrue(information.Any(item => item.Value == "3.9"));
            Assert.IsTrue(information.Any(item => item.Value == data.Structures.Count.ToString(CultureInfo.InvariantCulture)));

            Assert.IsTrue(
                information
                    .Where(item => item.InformationKind == HardwareInformationKind.Integer)
                    .All(item => !string.IsNullOrWhiteSpace(item.RawValue)));

            foreach (var structure in hardware.SubHardware.Cast<SMBIOSStructureHardware>())
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(structure.ID));
                Assert.IsFalse(string.IsNullOrWhiteSpace(structure.Name));

                Assert.AreEqual(HardwareType.Firmware, structure.HardwareType);
                Assert.AreEqual(string.Empty         , structure.Manufacturer);

                Assert.IsFalse(string.IsNullOrWhiteSpace(structure.Model));

                Assert.AreEqual(string.Empty, structure.SerialNumber);

                Assert.IsTrue(structure.Information.Count >= 4);

                Assert.AreEqual(0, structure.Sensors.Count    );
                Assert.AreEqual(0, structure.Controls.Count   );
                Assert.AreEqual(0, structure.SubHardware.Count);

                structure.Refresh();
            }

            hardware.Refresh();
        }

        /// <summary>
        /// Verifies that cached information is rebuilt after the localization culture changes.
        /// </summary>
        [TestMethod]
        public void HardwareRebuildsInformationForChangedCulture()
        {
            // Arrange
            var previousCulture = HardwareLocalization.Culture;

            try
            {
                HardwareLocalization.Culture = CultureInfo.InvariantCulture;

                var hardware   = new SMBIOSHardware(CreateSampleData());
                var rootFirst  = hardware.Information;
                var child      = (SMBIOSStructureHardware)hardware.SubHardware[0];
                var childFirst = child.Information;

                // Act
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");

                // Assert
                Assert.AreNotSame(rootFirst, hardware.Information);
                Assert.AreNotSame(childFirst, child.Information);
            }
            finally
            {
                HardwareLocalization.Culture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies hardware validation and the empty-data fallback.
        /// </summary>
        [TestMethod]
        public void HardwareValidatesStructuresAndHandlesEmptyData()
        {
            // Act
            var emptyHardware = new SMBIOSHardware(null);

            // Assert
            Assert.AreEqual(0           , emptyHardware.SubHardware.Count);
            Assert.AreEqual(6           , emptyHardware.Information.Count);
            Assert.AreEqual(string.Empty, emptyHardware.Manufacturer     );

            Assert.ThrowsExactly<ArgumentNullException>(
                () => new SMBIOSStructureHardware(new SMBIOSVersion(3, 9), null));

            Assert.ThrowsExactly<ArgumentNullException>(
                () => SMBIOSInformationFactory.CreateStructureInformation(new SMBIOSVersion(3, 9), null));
        }

        /// <summary>
        /// Verifies that the provider returns one root only for non-empty SMBIOS data.
        /// </summary>
        [TestMethod]
        public void ProviderReturnsHardwareOnlyForNonEmptyData()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new SMBIOSHardwareProvider((ISMBIOSReader)null));

            var reader   = new FakeSMBIOSReader { Data = null };
            var provider = new SMBIOSHardwareProvider(reader);

            Assert.AreEqual(0, provider.DiscoverHardware().Count);

            reader.Data = SMBIOSData.Empty;

            Assert.AreEqual(0, provider.DiscoverHardware().Count);

            reader.Data = CreateSampleData();

            var discovered = provider.DiscoverHardware();

            Assert.AreEqual(1, discovered.Count);

            Assert.IsInstanceOfType<SMBIOSHardware>(discovered[0]);

            Assert.AreEqual(reader.Data.Version, reader.Version);

            Assert.AreSame(reader.Data, reader.Refresh());
        }

        /// <summary>
        /// Verifies all comparison, equality and formatting operations of SMBIOS versions.
        /// </summary>
        [TestMethod]
        public void VersionImplementsValueSemantics()
        {
            // Act
            var older   = new SMBIOSVersion(2, 7);
            var current = new SMBIOSVersion(3, 9);
            var equal   = new SMBIOSVersion(3, 9);

            // Assert
            Assert.IsTrue(SMBIOSVersion.Empty.IsEmpty);
            Assert.IsTrue(older.IsLegacy);

            Assert.IsFalse(current.IsEmpty);
            Assert.IsFalse(current.IsLegacy);

            Assert.IsTrue(older < current);
            Assert.IsTrue(older <= current);
            Assert.IsTrue(current > older);
            Assert.IsTrue(current >= older);
            Assert.IsTrue(current == equal);

            Assert.IsFalse(current != equal);

            Assert.IsTrue(current.Equals(equal));
            Assert.IsTrue(current.Equals((object)equal));

            Assert.IsFalse(current.Equals((object)"3.9"));

            Assert.AreEqual(current.GetHashCode(), equal.GetHashCode());

            Assert.IsTrue(current.IsAtLeast(3, 8));

            Assert.IsFalse(current.IsAtLeast(4, 0));

            Assert.AreEqual("3.9", current.ToString());
        }

        /// <summary>
        /// Verifies data lookup behavior for matching and missing structures.
        /// </summary>
        [TestMethod]
        public void DataFindsStructuresAndBaseboards()
        {
            // Act
            var data = CreateSampleData();

            // Assert
            Assert.IsFalse(data.IsEmpty);

            Assert.IsNotNull(data.PrimaryBaseboard);
            Assert.IsNotNull(data.FindStructure(0x0002));

            Assert.IsNull(data.FindStructure(0x9999));

            Assert.AreEqual(1, data.GetStructures(SMBIOSStructureType.BaseboardOrModuleInformation).Count);
            Assert.AreEqual(0, data.GetStructures(SMBIOSStructureType.MemoryDevice).Count                );
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates representative firmware, baseboard and OEM records for hardware projection tests.
        /// </summary>
        private static SMBIOSData CreateSampleData()
        {
            var firmware = CreateStructure(
                new byte[]
                {
                    0, 0x12, 0x00, 0x00,
                    1, 2,
                    0x00, 0xE0,
                    3,
                    0,
                    0x40,
                    0,
                    0,
                    0,
                    0,
                    0,
                    3,
                    9,
                },
                "Firmware Vendor",
                "1.2.3",
                "2026-09-08");
            var baseboard = CreateStructure(
                new byte[]
                {
                    2, 0x0F, 0x02, 0x00,
                    1, 2, 3, 4, 5,
                    (byte)SMBIOSBaseboardFeatureFlags.HostingBoard,
                    6,
                    0, 0,
                    (byte)SMBIOSBaseboardType.Motherboard,
                    0,
                },
                "Board Vendor",
                "Board Product",
                "1.0",
                "SERIAL",
                "ASSET",
                "Chassis");
            var oem = CreateStructure(new byte[] { 200, 6, 0x03, 0x00, 0xAA, 0xBB });

            return SMBIOSParser.ParseRawSMBIOSData(
                CreateRawSMBIOSData(3, 9, 0, false, firmware, baseboard, oem, CreateEndOfTable()));
        }

        /// <summary>
        /// Supplies deterministic SMBIOS data to the provider.
        /// </summary>
        sealed class FakeSMBIOSReader : ISMBIOSReader
        {
            #region Properties

            /// <summary>
            /// Gets or sets the data returned by the fake reader.
            /// </summary>
            public SMBIOSData Data { get; set; }

            /// <inheritdoc/>
            public SMBIOSVersion Version => Data?.Version ?? SMBIOSVersion.Empty;

            #endregion

            #region Public

            /// <inheritdoc/>
            public SMBIOSData GetSMBIOSData()
            {
                return Data;
            }

            /// <inheritdoc/>
            public SMBIOSData Refresh()
            {
                return Data;
            }

            #endregion
        }

        #endregion
    }
}
