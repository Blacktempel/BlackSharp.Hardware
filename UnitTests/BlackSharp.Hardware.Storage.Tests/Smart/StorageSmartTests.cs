// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Localization;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Smart
{
    /// <summary>
    /// Verifies the behavior of storage SMART.
    /// </summary>
    [TestClass]
    public sealed class StorageSmartTests
    {
        #region Public

        /// <summary>
        /// Verifies that profile resolver recognizes NVMe and common SSD families.
        /// </summary>
        [TestMethod]
        public void ProfileResolverRecognizesNvmeAndCommonSsdFamilies()
        {
            // Act and assert
            Assert.AreEqual(SmartAttributeProfile.Unknown, SmartAttributeProfileResolver.Resolve(null));
            Assert.AreEqual(
                SmartAttributeProfile.NVMe,
                SmartAttributeProfileResolver.Resolve(new StorageDevice
                {
                    BusType       = StorageBusType.Nvme,
                    TransportKind = StorageTransportKind.Nvme,
                }));
            Assert.AreEqual(
                SmartAttributeProfile.Samsung,
                SmartAttributeProfileResolver.Resolve(CreateAtaDevice("Samsung SSD 860 EVO")));
            Assert.AreEqual(
                SmartAttributeProfile.Intel,
                SmartAttributeProfileResolver.Resolve(CreateAtaDevice("INTEL SSDSC2KW512G8")));
            Assert.AreEqual(
                SmartAttributeProfile.WDC,
                SmartAttributeProfileResolver.Resolve(CreateAtaDevice("WDS100T2B0A")));
            Assert.AreEqual(
                SmartAttributeProfile.KingstonSA400,
                SmartAttributeProfileResolver.Resolve(CreateAtaDevice("KINGSTON SA400S37480G")));
        }

        /// <summary>
        /// Verifies that catalog returns profile definitions localized names and unknown fallbacks.
        /// </summary>
        [TestMethod]
        public void CatalogReturnsProfileDefinitionsLocalizedNamesAndUnknownFallbacks()
        {
            // Act
            var samsung = SmartAttributeCatalog.GetDefinition(SmartAttributeProfile.Samsung, 0xB1);

            // Assert
            Assert.IsNotNull(samsung);

            Assert.AreEqual((byte)0xB1, samsung.ID);

            Assert.IsFalse(string.IsNullOrWhiteSpace(samsung.AttributeKey));
            Assert.IsFalse(string.IsNullOrWhiteSpace(samsung.TextKey));

            Assert.IsTrue(SmartAttributeCatalog.GetDefinitions(SmartAttributeProfile.Samsung).Count > 10);

            var provider = new DictionaryTextProvider(new Dictionary<string, string>
            {
                [samsung.TextKey] = "Localized Wear",
            });

            Assert.AreEqual(
                "Localized Wear",
                SmartAttributeCatalog.GetDisplayName(SmartAttributeProfile.Samsung, 0xB1, provider));
            Assert.AreEqual(
                "Unknown SMART Attribute 0xFE",
                SmartAttributeCatalog.GetDisplayName(SmartAttributeProfile.Samsung, 0xFE, provider));
            Assert.AreEqual("Unknown SMART Attribute 0x0A", SmartAttributeCatalog.BuildUnknownAttributeName(0x0A));
        }

        /// <summary>
        /// Verifies that metadata applicator populates keys and canonical names.
        /// </summary>
        [TestMethod]
        public void MetadataApplicatorPopulatesKeysAndCanonicalNames()
        {
            // Arrange
            var device = CreateAtaDevice("Samsung SSD 860 EVO");

            device.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xB1 });
            device.SmartAttributes.Add(new SmartAttributeEntry
            {
                ID   = 0xC2,
                Name = "Explicit Temperature",
            });

            // Act
            SmartAttributeMetadataApplicator.Apply(device);

            // Assert
            Assert.AreEqual(SmartAttributeProfile.Samsung, device.SmartAttributeProfile);

            Assert.IsFalse(string.IsNullOrWhiteSpace(device.SmartAttributes[0].AttributeKey));
            Assert.IsFalse(string.IsNullOrWhiteSpace(device.SmartAttributes[0].Name));

            Assert.AreNotEqual("Explicit Temperature", device.SmartAttributes[1].Name);

            Assert.IsFalse(string.IsNullOrWhiteSpace(device.SmartAttributes[1].Name));

            SmartAttributeMetadataApplicator.Apply(null);
        }

        /// <summary>
        /// Verifies that NVMe health maps life spare and critical warnings to severity.
        /// </summary>
        [TestMethod]
        public void NvmeHealthMapsLifeSpareAndCriticalWarningsToSeverity()
        {
            // Act and assert
            AssertNvmeStatus(StorageTestData.CreateNvmeSmartLog(percentageUsed: 8) , StorageHealthStatus.Good   );
            AssertNvmeStatus(StorageTestData.CreateNvmeSmartLog(percentageUsed: 90), StorageHealthStatus.Caution);
            AssertNvmeStatus(StorageTestData.CreateNvmeSmartLog(percentageUsed: 94), StorageHealthStatus.Warning);
            AssertNvmeStatus(StorageTestData.CreateNvmeSmartLog(percentageUsed: 97), StorageHealthStatus.Bad    );
            AssertNvmeStatus(StorageTestData.CreateNvmeSmartLog(1), StorageHealthStatus.Bad    );
            AssertNvmeStatus(
                StorageTestData.CreateNvmeSmartLog(availableSpare: 9, spareThreshold: 10),
                StorageHealthStatus.Bad);
            AssertNvmeStatus(
                StorageTestData.CreateNvmeSmartLog(availableSpare: 10, spareThreshold: 10),
                StorageHealthStatus.Caution);
        }

        /// <summary>
        /// Verifies that virtual NVMe and invalid SMART data have unknown health.
        /// </summary>
        [TestMethod]
        public void VirtualNvmeAndInvalidSmartDataHaveUnknownHealth()
        {
            // Act
            var virtualDevice = CreateNvmeDevice(StorageTestData.CreateNvmeSmartLog(1));

            virtualDevice.ProductName = "VMware Virtual NVMe Disk";

            // Assert
            Assert.IsNull(virtualDevice.HealthStatus);
            Assert.IsNull(virtualDevice.HealthStatusReason);

            var noSmart = new StorageDevice();

            Assert.IsNull(noSmart.HealthStatus);
            Assert.IsNull(noSmart.HealthStatusReason);

            noSmart.SupportsSmart = true;

            Assert.IsNull(noSmart.HealthStatus);
        }

        /// <summary>
        /// Verifies that ATA health detects threshold failures sector warnings and duplicates.
        /// </summary>
        [TestMethod]
        public void AtaHealthDetectsThresholdFailuresSectorWarningsAndDuplicates()
        {
            // Arrange
            var good = CreateAtaDevice("Generic HDD");

            good.SmartAttributeProfile = SmartAttributeProfile.Smart;

            // Act
            good.SmartAttributes.Add(new SmartAttributeEntry
            {
                ID             = 0x05,
                RawValue       = 0,
                CurrentValue   = 100,
                ThresholdValue = 10,
            });

            // Assert
            Assert.AreEqual(StorageHealthStatus.Good, good.HealthStatus);

            var caution = StorageDeviceCloneForSmart(good);

            caution.SmartAttributes[0].RawValue = 3;

            Assert.AreEqual(StorageHealthStatus.Caution, caution.HealthStatus);

            Assert.IsFalse(string.IsNullOrWhiteSpace(caution.HealthStatusReason));

            var bad = StorageDeviceCloneForSmart(good);

            bad.SmartAttributes.Add(new SmartAttributeEntry
            {
                ID             = 0x01,
                CurrentValue   = 5,
                ThresholdValue = 10,
            });

            Assert.AreEqual(StorageHealthStatus.Bad, bad.HealthStatus);

            Assert.IsFalse(string.IsNullOrWhiteSpace(bad.HealthStatusReason));

            var duplicate = StorageDeviceCloneForSmart(good);

            duplicate.SmartAttributes.Add(new SmartAttributeEntry { ID = 0x05 });

            Assert.IsNull(duplicate.HealthStatus);
            Assert.IsNull(duplicate.HealthStatusReason);
        }

        /// <summary>
        /// Verifies that ATA summary reads temperature power and Samsung life values.
        /// </summary>
        [TestMethod]
        public void AtaSummaryReadsTemperaturePowerAndSamsungLifeValues()
        {
            // Arrange
            var device = CreateAtaDevice("Samsung SSD 860 EVO");

            device.SmartAttributeProfile = SmartAttributeProfile.Samsung;

            device.SmartAttributes.Add(new SmartAttributeEntry
            {
                ID       = 0xC2,
                RawValue = 35,
            });
            device.SmartAttributes.Add(new SmartAttributeEntry
            {
                ID           = 0xB1,
                CurrentValue = 87,
                RawValue     = 12,
            });
            device.SmartAttributes.Add(new SmartAttributeEntry
            {
                ID       = 0x0C,
                RawValue = 55,
            });

            // Act
            device.SmartAttributes.Add(new SmartAttributeEntry
            {
                ID       = 0x09,
                RawValue = 1234,
            });

            // Assert
            Assert.AreEqual(35         , device.Temperature      );
            Assert.AreEqual(87         , device.Health           );
            Assert.AreEqual(12         , device.WearLevelingCount);
            Assert.AreEqual((ulong)55  , device.PowerOnCount     );
            Assert.AreEqual((ulong)1234, device.PowerOnHours     );

            Assert.IsNull(device.TemperatureWarning);
            Assert.IsNull(device.TemperatureCritical);
        }

        /// <summary>
        /// Verifies that summary settings resolve vendor specific units and flags.
        /// </summary>
        [TestMethod]
        public void SummarySettingsResolveVendorSpecificUnitsAndFlags()
        {
            // Act
            var samsung = SmartAttributeSummarySettingsResolver.Resolve(CreateAtaDevice("Samsung SSD 860 EVO"));

            // Assert
            Assert.AreEqual(SmartAttributeProfile.Samsung      , samsung.Profile          );
            Assert.AreEqual(SmartHostReadWriteUnit.Unit512Bytes, samsung.HostReadWriteUnit);

            var intel = SmartAttributeSummarySettingsResolver.Resolve(CreateAtaDevice("INTEL SSDSC2KW512G8"));

            Assert.AreEqual(SmartAttributeProfile.Intel     , intel.Profile          );
            Assert.AreEqual(SmartHostReadWriteUnit.Unit32MiB, intel.HostReadWriteUnit);

            var empty = SmartAttributeSummarySettingsResolver.Resolve(null);

            Assert.AreEqual(SmartAttributeProfile.Unknown , empty.Profile          );
            Assert.AreEqual(SmartHostReadWriteUnit.Unknown, empty.HostReadWriteUnit);
        }

        /// <summary>
        /// Verifies that SMART attribute identity and display name are stable.
        /// </summary>
        [TestMethod]
        public void SmartAttributeIdentityAndDisplayNameAreStable()
        {
            // Arrange
            var left = new SmartAttributeEntry
            {
                ID           = 0xC2,
                AttributeKey = "Temperature",
                Name         = "Drive Temperature",
                RawValue     = 30,
            };

            var right = new SmartAttributeEntry
            {
                ID           = 0xC2,
                AttributeKey = "Temperature",
                RawValue     = 99,
            };

            // Act and assert
            Assert.IsTrue(left.Equals(right));
            Assert.IsTrue(left == right);

            Assert.AreEqual(left.GetHashCode()            , right.GetHashCode()   );
            Assert.AreEqual("Drive Temperature"           , left.GetDisplayName() );
            Assert.AreEqual("Unknown SMART Attribute 0xC2", right.GetDisplayName());

            right.AttributeKey = "Other";

            Assert.IsTrue(left != right);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create ATA device.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>A new ATA device instance.</returns>
        private static StorageDevice CreateAtaDevice(string model)
        {
            return new StorageDevice
            {
                ProductName   = model,
                DisplayName   = model,
                SupportsSmart = true,
                BusType       = StorageBusType.Sata,
                TransportKind = StorageTransportKind.Ata,
            };
        }

        /// <summary>
        /// Verifies that create NVMe device.
        /// </summary>
        /// <param name="log">The log used by the operation.</param>
        /// <returns>A new NVMe device instance.</returns>
        private static StorageDevice CreateNvmeDevice(byte[] log)
        {
            var device = new StorageDevice
            {
                ProductName           = "Test NVMe",
                SupportsSmart         = true,
                SmartAttributeProfile = SmartAttributeProfile.NVMe,
                BusType               = StorageBusType.Nvme,
                TransportKind         = StorageTransportKind.Nvme,
            };

            device.Nvme.SmartLogData = log;

            NvmeSmartLogParser.ApplySmartLog(device, log);

            return device;
        }

        /// <summary>
        /// Verifies that storage device clone for SMART.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>A clone of the supplied storage device.</returns>
        private static StorageDevice StorageDeviceCloneForSmart(StorageDevice source)
        {
            return StorageDeviceCloneHelper.Clone(source);
        }

        /// <summary>
        /// Asserts NVMe status.
        /// </summary>
        /// <param name="log">The log used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertNvmeStatus(byte[] log, StorageHealthStatus expected)
        {
            var device = CreateNvmeDevice(log);

            Assert.AreEqual(expected, device.HealthStatus);

            if (expected != StorageHealthStatus.Good)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(device.HealthStatusReason));
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides dictionary text services to the hardware monitoring pipeline.
        /// </summary>
        sealed class DictionaryTextProvider : ILocalizedTextProvider
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="DictionaryTextProvider"/> class.
            /// </summary>
            /// <param name="values">The values used by the operation.</param>
            public DictionaryTextProvider(IReadOnlyDictionary<string, string> values)
            {
                _values = values;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known values entries used by this component.
            /// </summary>
            private readonly IReadOnlyDictionary<string, string> _values;

            #endregion

            #region Public

            /// <inheritdoc/>
            public string GetText(string key)
            {
                return key != null && _values.TryGetValue(key, out var value)
                     ? value
                     : string.Empty;
            }

            #endregion
        }

        #endregion
    }
}
