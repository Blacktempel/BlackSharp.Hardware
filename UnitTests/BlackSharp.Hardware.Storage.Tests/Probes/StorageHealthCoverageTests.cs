// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies storage health classification across threshold and raw-value edge cases.
    /// </summary>
    [TestClass]
    public sealed class StorageHealthCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies SSD health ignores temperature thresholds and evaluates portable thresholds.
        /// </summary>
        [TestMethod]
        public void SsdHealthCoversIgnoredValidAndFailedThresholds()
        {
            // Arrange
            var good = CreateAtaHealthDevice(SmartAttributeProfile.SSD);

            // Act and assert
            good.SmartAttributes.Add(null);
            good.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xC2, CurrentValue = 1, ThresholdValue = 100 });
            good.SmartAttributes.Add(new SmartAttributeEntry { ID = 0x05, CurrentValue = 100, ThresholdValue = 10 });

            Assert.AreEqual(StorageHealthStatus.Good, good.HealthStatus);

            var bad = CreateAtaHealthDevice(SmartAttributeProfile.SSD);

            bad.SmartAttributes.Add(null);
            bad.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xC2, CurrentValue = 1, ThresholdValue = 100 });
            bad.SmartAttributes.Add(new SmartAttributeEntry { ID = 0x05, CurrentValue = 9, ThresholdValue = 10 });

            Assert.AreEqual(StorageHealthStatus.Bad, bad.HealthStatus);

            Assert.IsFalse(string.IsNullOrWhiteSpace(bad.HealthStatusReason));

            var unknown = CreateAtaHealthDevice(SmartAttributeProfile.SSD);

            unknown.SmartAttributes.Add(null);
            unknown.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xC2, CurrentValue = 1, ThresholdValue = 100 });
            unknown.SmartAttributes.Add(new SmartAttributeEntry { ID = 0x05, CurrentValue = 9, ThresholdValue = 0 });

            Assert.IsNull(unknown.HealthStatus);
        }

        /// <summary>
        /// Verifies HDD health handles null entries, thresholds, sector counters, and unavailable sentinels.
        /// </summary>
        [TestMethod]
        public void HddHealthCoversThresholdSectorAndSentinelStates()
        {
            // Arrange
            var threshold = CreateAtaHealthDevice(SmartAttributeProfile.Smart);

            // Act and assert
            threshold.SmartAttributes.Add(null);
            threshold.SmartAttributes.Add(new SmartAttributeEntry { ID = 0x01, CurrentValue = 1, ThresholdValue = 2 });

            Assert.AreEqual(StorageHealthStatus.Bad, threshold.HealthStatus);

            var sentinel = CreateAtaHealthDevice(SmartAttributeProfile.Smart);

            sentinel.SmartAttributes.Add(null);
            sentinel.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xC5, RawValue = uint.MaxValue });

            Assert.AreEqual(StorageHealthStatus.Good, sentinel.HealthStatus);

            var caution = CreateAtaHealthDevice(SmartAttributeProfile.Smart);

            caution.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xC6, RawValue = 2 });

            Assert.AreEqual(StorageHealthStatus.Caution, caution.HealthStatus);

            Assert.IsFalse(string.IsNullOrWhiteSpace(caution.HealthStatusReason));

            var unknown = CreateAtaHealthDevice(SmartAttributeProfile.Smart);

            unknown.SmartAttributes.Add(new SmartAttributeEntry { ID = 0xAA });

            Assert.IsNull(unknown.HealthStatus);
        }

        /// <summary>
        /// Verifies all NVMe critical warning reasons and the non-actionable spare threshold edge case.
        /// </summary>
        [TestMethod]
        public void NvmeHealthReasonIncludesEveryCriticalWarningBit()
        {
            // Arrange
            var critical = CreateNvmeHealthDevice(
                StorageTestData.CreateNvmeSmartLog(criticalWarning: 0x3F, percentageUsed: 94));

            // Act and assert
            var reason = critical.HealthStatusReason;

            Assert.AreEqual(StorageHealthStatus.Bad, critical.HealthStatus);

            Assert.IsFalse(string.IsNullOrWhiteSpace(reason));

            Assert.IsTrue(reason.Split(new[] { Environment.NewLine }, StringSplitOptions.None).Length >= 6);

            var fullSpare = CreateNvmeHealthDevice(
                StorageTestData.CreateNvmeSmartLog(availableSpare: 100, spareThreshold: 100));

            Assert.AreEqual(StorageHealthStatus.Good, fullSpare.HealthStatus);

            Assert.IsTrue(string.IsNullOrWhiteSpace(fullSpare.HealthStatusReason));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates an ATA-like device with an explicit SMART profile.
        /// </summary>
        private static StorageDevice CreateAtaHealthDevice(SmartAttributeProfile profile)
        {
            return new StorageDevice
            {
                ProductName           = "Health device",
                SupportsSmart         = true,
                SmartAttributeProfile = profile,
                BusType               = StorageBusType.Sata,
                TransportKind         = StorageTransportKind.Ata
            };
        }

        /// <summary>
        /// Creates an NVMe device and decodes its SMART log.
        /// </summary>
        private static StorageDevice CreateNvmeHealthDevice(byte[] smartLog)
        {
            var device = new StorageDevice
            {
                ProductName           = "NVMe health device",
                SupportsSmart         = true,
                SmartAttributeProfile = SmartAttributeProfile.NVMe,
                BusType               = StorageBusType.Nvme,
                TransportKind         = StorageTransportKind.Nvme
            };

            device.Nvme.SmartLogData = smartLog;

            NvmeSmartLogParser.ApplySmartLog(device, smartLog);

            return device;
        }

        #endregion
    }
}
