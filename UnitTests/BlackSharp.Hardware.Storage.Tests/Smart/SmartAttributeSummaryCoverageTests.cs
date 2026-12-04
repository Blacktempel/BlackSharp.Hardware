// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Smart
{
    /// <summary>
    /// Verifies SMART summaries for every selectable vendor interpretation profile.
    /// </summary>
    [TestClass]
    public sealed class SmartAttributeSummaryCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies every summary operation against every explicit profile and every possible ATA attribute ID.
        /// </summary>
        [TestMethod]
        public void Summaries_AllProfilesAndAttributeIDs_AreHandled()
        {
            // Act and assert
            foreach (SmartAttributeProfile profile in Enum.GetValues(typeof(SmartAttributeProfile)))
            {
                var device = CreateDevice(profile);

                _ = SmartAttributeSummaryReader.GetTemperature(device);
                _ = SmartAttributeSummaryReader.GetHealth(device);
                _ = SmartAttributeSummaryReader.GetHostReads(device);
                _ = SmartAttributeSummaryReader.GetHostWrites(device);
                _ = SmartAttributeSummaryReader.GetNandWrites(device);
                _ = SmartAttributeSummaryReader.GetBytesErased(device);
                _ = SmartAttributeSummaryReader.GetWearLevelingCount(device);
                _ = SmartAttributeSummaryReader.GetPowerOnCount(device);
                _ = SmartAttributeSummaryReader.GetPowerOnHours(device);
                _ = SmartAttributeSummaryReader.GetTemperatureWarning(device);
                _ = SmartAttributeSummaryReader.GetTemperatureCritical(device);
            }
        }

        /// <summary>
        /// Verifies null, sentinel, boundary, and missing-attribute behavior of public summaries.
        /// </summary>
        [TestMethod]
        public void Summaries_NullMissingAndBoundaryValues_AreHandled()
        {
            // Act and assert
            Assert.IsNull(SmartAttributeSummaryReader.GetTemperature(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetHealth(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetHostReads(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetHostWrites(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetNandWrites(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetBytesErased(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetWearLevelingCount(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetPowerOnCount(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetPowerOnHours(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetTemperatureWarning(null));
            Assert.IsNull(SmartAttributeSummaryReader.GetTemperatureCritical(null));

            var empty = new StorageDevice { SmartAttributeProfile = SmartAttributeProfile.Smart };

            Assert.IsNull(SmartAttributeSummaryReader.GetTemperature(empty));
            Assert.IsNull(SmartAttributeSummaryReader.GetHealth(empty));
            Assert.IsNull(SmartAttributeSummaryReader.GetHostReads(empty));
            Assert.IsNull(SmartAttributeSummaryReader.GetHostWrites(empty));

            var NVMe = CreateDevice(SmartAttributeProfile.NVMe);

            NVMe.SmartAttributes.Single(attribute => attribute.ID == Constants.NvmeSmartAttributeIDs.CompositeTemperature).RawValue = 0;
            NVMe.SmartAttributes.Single(attribute => attribute.ID == Constants.NvmeSmartAttributeIDs.PercentageUsed).RawValue       = 200;

            Assert.IsNull(SmartAttributeSummaryReader.GetTemperature(NVMe));

            Assert.IsTrue(SmartAttributeSummaryReader.GetHealth(NVMe) is null or 0);
        }

        /// <summary>
        /// Verifies temperature, attribute lookup, percentage, and unit conversion helper boundaries.
        /// </summary>
        [TestMethod]
        public void SummaryHelpersCoverTemperatureLookupPercentageAndUnitBoundaries()
        {
            // Act and assert
            Assert.IsNull(SmartAttributeSummaryReader.ClampPercentage(-1));
            Assert.IsNull(SmartAttributeSummaryReader.ClampPercentage(101));

            Assert.AreEqual(50, SmartAttributeSummaryReader.ClampPercentage(50));

            Assert.IsNull(SmartAttributeSummaryReader.TryReadNvmeIdentifyThresholdKelvin(null, 0));
            Assert.IsNull(SmartAttributeSummaryReader.TryReadNvmeIdentifyThresholdKelvin(new byte[1], 0));

            var identify = new byte[512];

            identify[266] = 0x2C;
            identify[267] = 0x01;

            Assert.AreEqual((ushort)300, SmartAttributeSummaryReader.TryReadNvmeIdentifyThresholdKelvin(identify, 266));
            Assert.AreEqual((ushort)300, SmartAttributeSummaryReader.GetNvmeIdentifyTemperatureThresholdKelvin(
                new StorageDevice { Nvme = new StorageNvmeInfo { IdentifyControllerData = identify } },
                266,
                350));
            Assert.AreEqual((ushort)350, SmartAttributeSummaryReader.GetNvmeIdentifyTemperatureThresholdKelvin(new StorageDevice(), 266, 350));

            Assert.IsNull(SmartAttributeSummaryReader.GetNvmeTemperatureThreshold(null, 266, 350));
            Assert.IsNull(SmartAttributeSummaryReader.GetNvmeTemperatureThreshold(new StorageDevice(), 266, 350));

            var NVMe = new StorageDevice
            {
                SmartAttributeProfile = SmartAttributeProfile.NVMe,
                Nvme                  = new StorageNvmeInfo { IntelIdentifyControllerData = identify }
            };

            Assert.AreEqual(27, SmartAttributeSummaryReader.GetNvmeTemperatureThreshold(NVMe, 266, 350));

            Assert.IsTrue(SmartAttributeSummaryReader.IsNvme(NVMe, SmartAttributeProfile.NVMe));

            Assert.IsFalse(SmartAttributeSummaryReader.IsNvme(null, SmartAttributeProfile.Smart));

            Assert.IsNull(SmartAttributeSummaryReader.FindAttribute(null, 1));
            Assert.IsNull(SmartAttributeSummaryReader.FindAttribute(new StorageDevice(), null));

            var attributes = new StorageDevice
            {
                SmartAttributes = new List<SmartAttributeEntry>
                {
                    null,
                    new SmartAttributeEntry { ID = 2 }
                }
            };

            Assert.AreEqual((byte)2, SmartAttributeSummaryReader.FindAttribute(attributes, 1, 2).ID);

            Assert.IsNull(SmartAttributeSummaryReader.FindAttribute(attributes, 3));

            Assert.IsNull(SmartAttributeSummaryReader.ExtractAtaTemperatureFromC2(null, null));

            Assert.AreEqual(50, SmartAttributeSummaryReader.ExtractAtaTemperatureFromC2(
                new StorageDevice { ProductName = "SAMSUNG SV" },
                new SmartAttributeEntry { RawValue = 500 }));
            Assert.AreEqual(40, SmartAttributeSummaryReader.ExtractAtaTemperatureFromC2(
                new StorageDevice(),
                new SmartAttributeEntry { RawValue = 40 }));
            Assert.AreEqual(25, SmartAttributeSummaryReader.ExtractAtaTemperatureFromC2(
                new StorageDevice(),
                new SmartAttributeEntry { RawValue = 256 }));

            Assert.IsNull(SmartAttributeSummaryReader.ExtractAtaTemperatureFromC2(
                new StorageDevice(),
                new SmartAttributeEntry { RawValue = 0 }));
            Assert.IsNull(SmartAttributeSummaryReader.ExtractAtaTemperatureFromByte0(null));
            Assert.IsNull(SmartAttributeSummaryReader.ExtractAtaTemperatureFromByte0(new SmartAttributeEntry { RawValue = 0 }));

            Assert.AreEqual(42, SmartAttributeSummaryReader.ExtractAtaTemperatureFromByte0(new SmartAttributeEntry { RawValue = 42 }));

            foreach (SmartHostReadWriteUnit unit in Enum.GetValues(typeof(SmartHostReadWriteUnit)))
            {
                _ = SmartAttributeSummaryReader.ConvertHostUnitsToBytes(
                    new SmartAttributeEntry { RawValue = 4096 },
                    unit,
                    true,
                    SmartHostReadWriteUnit.Unit512Bytes);
            }

            Assert.IsNull(SmartAttributeSummaryReader.ConvertHostUnitsToBytes(
                null,
                SmartHostReadWriteUnit.Unit512Bytes,
                false,
                SmartHostReadWriteUnit.Unknown));

            Assert.AreEqual(512_000UL, SmartAttributeSummaryReader.ConvertNvmeDataUnitsToBytes(1));
            Assert.AreEqual(512UL, SmartAttributeSummaryReader.Convert512ByteUnitsToBytes(1));
            Assert.AreEqual(32UL * 1024UL * 1024UL, SmartAttributeSummaryReader.Convert32MiBUnitsToBytes(1));

            Assert.IsNull(SmartAttributeSummaryReader.ConvertUnitsToBytes(ulong.MaxValue, 512));
        }

        /// <summary>
        /// Verifies life interpretation flags and SanDisk profile-specific rules.
        /// </summary>
        [TestMethod]
        public void LifeHelpersCoverFlagsAndSanDiskProfiles()
        {
            // Arrange
            var entry = new SmartAttributeEntry { CurrentValue = 70, RawValue = 20 };

            // Act and assert
            Assert.IsNull(SmartAttributeSummaryReader.EvaluateLifeWithFlags(null, SmartLifeInterpretationFlags.None));

            Assert.AreEqual(80, SmartAttributeSummaryReader.EvaluateLifeWithFlags(entry, SmartLifeInterpretationFlags.RawValueIncrement));
            Assert.AreEqual(20, SmartAttributeSummaryReader.EvaluateLifeWithFlags(entry, SmartLifeInterpretationFlags.RawValue)         );
            Assert.AreEqual(70, SmartAttributeSummaryReader.EvaluateLifeWithFlags(entry, SmartLifeInterpretationFlags.None)             );

            var settings = new SmartAttributeSummarySettings();
            var cloud    = new StorageDevice();

            Assert.IsNull(SmartAttributeSummaryReader.EvaluateSanDiskAndWdcLife(cloud, SmartAttributeProfile.SanDiskCloud, settings));

            cloud.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xF5, CurrentValue = 75 });

            Assert.AreEqual(75, SmartAttributeSummaryReader.EvaluateSanDiskAndWdcLife(cloud, SmartAttributeProfile.SanDiskCloud, settings));

            var sandisk = new StorageDevice();

            sandisk.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xE6, CurrentValue = 65, RawValue = 2500 });

            Assert.AreEqual(65, SmartAttributeSummaryReader.EvaluateSanDiskAndWdcLife(sandisk, SmartAttributeProfile.SanDiskDell, settings));

            settings.LifeFlags = SmartLifeInterpretationFlags.SanDiskUsbMemory;

            Assert.IsNull(SmartAttributeSummaryReader.EvaluateSanDiskAndWdcLife(sandisk, SmartAttributeProfile.SanDisk, settings));

            settings.LifeFlags = SmartLifeInterpretationFlags.SanDiskHundredthsInTwoBytes;

            Assert.AreEqual(75, SmartAttributeSummaryReader.EvaluateSanDiskAndWdcLife(sandisk, SmartAttributeProfile.SanDisk, settings));

            settings.LifeFlags = SmartLifeInterpretationFlags.SanDiskCurrentValue;

            Assert.AreEqual(65, SmartAttributeSummaryReader.EvaluateSanDiskAndWdcLife(sandisk, SmartAttributeProfile.SanDisk, settings));

            settings.LifeFlags = SmartLifeInterpretationFlags.None;

            Assert.AreEqual(91, SmartAttributeSummaryReader.EvaluateSanDiskAndWdcLife(
                new StorageDevice
                {
                    SmartAttributes = new List<SmartAttributeEntry>
                    {
                        new SmartAttributeEntry { ID = 0xE6, RawValue = 9UL << 8 }
                    }
                },
                SmartAttributeProfile.SanDisk,
                settings));

            foreach (SmartAttributeProfile profile in Enum.GetValues(typeof(SmartAttributeProfile)))
            {
                _ = SmartAttributeSummaryReader.UsesConfiguredHostUnits(profile);
                _ = SmartAttributeSummaryReader.IsSanDiskBaseProfile(profile);
                _ = SmartAttributeSummaryReader.IsSanDiskGbStyleProfile(profile);
            }
        }

        #endregion

        #region Private

        private static StorageDevice CreateDevice(SmartAttributeProfile profile)
        {
            var attributes = Enumerable.Range(0, 256)
                .Select(value => new SmartAttributeEntry
                {
                    ID             = (byte)value,
                    CurrentValue   = 90,
                    WorstValue     = 80,
                    RawValue       = (ulong)(value + 100),
                    ThresholdValue = 10,
                    StatusFlags    = 1,
                })
                .ToList();

            var identifyData = new byte[512];
            identifyData[266] = 0x57;
            identifyData[267] = 0x01;
            identifyData[268] = 0x5C;
            identifyData[269] = 0x01;

            return new StorageDevice
            {
                BusType               = profile == SmartAttributeProfile.NVMe ? StorageBusType.Nvme : StorageBusType.Sata,
                SmartAttributeProfile = profile,
                SmartAttributes       = attributes,
                Nvme = new StorageNvmeInfo
                {
                    IdentifyControllerData = identifyData,
                },
            };
        }

        #endregion
    }
}
