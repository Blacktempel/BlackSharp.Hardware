// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Reporting;

namespace BlackSharp.Hardware.Storage.Tests.Reporting
{
    /// <summary>
    /// Verifies the behavior of storage presentation.
    /// </summary>
    [TestClass]
    public sealed class StoragePresentationTests
    {
        #region Public

        /// <summary>
        /// Verifies that information factory formats identity capacity interface and temperatures.
        /// </summary>
        [TestMethod]
        public void InformationFactoryFormatsIdentityCapacityInterfaceAndTemperatures()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            // Act
            var information =
                StorageHardwareInformationFactory.Create("Storage/Test", device);

            // Assert
            AssertInformation(information, "Serial Number"       , HardwareInformationKind.Identifier, "SERIAL-1", "SERIAL-1");
            AssertInformation(information, "Firmware Version"    , HardwareInformationKind.Version   , "FW1.2"   , "FW1.2"   );
            AssertInformation(information, "Interface"           , HardwareInformationKind.Text      , "Nvme"    , "Nvme"    );
            AssertInformation(information, "Capacity"            , HardwareInformationKind.Number    , "2000 GB" , "2000"    );
            AssertInformation(information, "Warning Temperature" , HardwareInformationKind.Number    , "70 °C"   , "70"      );
            AssertInformation(information, "Critical Temperature", HardwareInformationKind.Number    , "75 °C"   , "75"      );
            Assert.IsTrue(information.All(item => item.ID.StartsWith("Storage/Test/Information/", StringComparison.Ordinal)));

            Assert.AreEqual(0, StorageHardwareInformationFactory.Create("Storage/Test", null).Count);
        }

        /// <summary>
        /// Verifies that information factory omits unavailable values and deduplicates interface names.
        /// </summary>
        [TestMethod]
        public void InformationFactoryOmitsUnavailableValuesAndDeduplicatesInterfaceNames()
        {
            // Arrange
            var device = new StorageDevice
            {
                DeviceInstanceID = "test",
                SdProtocolName   = "NVMe",
                TransportKind    = StorageTransportKind.Nvme,
                BusType          = StorageBusType.Nvme,
            };

            // Act
            var information =
                StorageHardwareInformationFactory.Create("Storage/Test", device);

            // Assert
            Assert.AreEqual("NVMe", information.Single(item => item.Name == "Interface").Value);

            Assert.IsFalse(information.Any(item => item.Name == "Serial Number"));
            Assert.IsFalse(information.Any(item => item.Name == "Firmware Version"));
            Assert.IsFalse(information.Any(item => item.Name == "Capacity"));
        }

        /// <summary>
        /// Verifies that state factory builds health power partitions and sorted SMART attributes.
        /// </summary>
        [TestMethod]
        public void StateFactoryBuildsHealthPowerPartitionsAndSortedSmartAttributes()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            device.SmartAttributes.Reverse();

            // Act
            var state =
                StorageHardwareStateFactory.Create("Storage/Test", device);

            // Assert
            var healthStatus = state.Single(item => item.ID == "Storage/Test/State/HealthStatus");

            Assert.AreEqual("Good" , healthStatus.Value);
            Assert.AreEqual("Good" , healthStatus.RawValue);
            Assert.AreEqual("482 h", state.Single(item => item.Name == "Power-On Time").Value);

            var partitions = state.Single(item => item.Name == "Partitions");

            Assert.AreEqual(HardwareStateKind.List, partitions.StateKind);
            Assert.AreEqual("2"                   , partitions.Value    );
            CollectionAssert.AreEqual(
                new[] { "Partition 1", "Partition 2" },
                partitions.Children.Select(item => item.Name).ToArray());

            var first = partitions.Children[0];

            Assert.AreEqual("C:"     , first.Children.Single(item => item.Name == "Drive Letter").Value);
            Assert.AreEqual("1500 GB", first.Children.Single(item => item.Name == "Capacity").Value    );
            Assert.AreEqual("400 GB" , first.Children.Single(item => item.Name == "Free Space").Value  );

            var attributes  = state.Single(item => item.Name == "SMART Attributes");
            var expectedIDs = device.SmartAttributes.Select(item => item.ID).OrderBy(value => value).ToArray();
            var actualIDs   = attributes.Children
                .Select(item => Convert.ToByte(item.ID.Substring(item.ID.LastIndexOf('/') + 1), 16))
                .ToArray();

            CollectionAssert.AreEqual(expectedIDs, actualIDs);
            Assert.AreEqual(0, StorageHardwareStateFactory.Create("Storage/Test", null).Count);
        }

        /// <summary>
        /// Verifies that the state factory marks unavailable SMART health and omits empty groups.
        /// </summary>
        [TestMethod]
        public void StateFactoryOmitsEmptyGroupsAndUnavailableValues()
        {
            // Arrange
            var device = new StorageDevice
            {
                DeviceInstanceID = "test",
            };

            // Act
            var healthState = StorageHardwareStateFactory.Create("Storage/Test", device).Single();
            device.Partitions.Add(new StoragePartitionInfo { PartitionNumber = 3 });

            var partitions = StorageHardwareStateFactory
                .Create("Storage/Test", device)
                .Single(item => item.Name == "Partitions");

            // Assert
            Assert.AreEqual("Storage/Test/State/HealthStatus", healthState.ID);
            Assert.AreEqual(HardwareStateKind.Enumeration    , healthState.StateKind);
            Assert.AreEqual(string.Empty                     , healthState.RawValue);

            Assert.AreEqual("Partitions", partitions.Name                      );
            Assert.AreEqual(1           , partitions.Children.Count            );
            Assert.AreEqual(0           , partitions.Children[0].Children.Count);
        }

        /// <summary>
        /// Verifies that report builder includes all diagnostic sections and raw buffers.
        /// </summary>
        [TestMethod]
        public void ReportBuilderIncludesAllDiagnosticSectionsAndRawBuffers()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            device.Nvme.IntelIdentifyControllerData = new byte[] { 0xAA, 0xBB };

            device.Nvme.IntelSmartLogData = new byte[] { 0xCC, 0xDD };

            // Act
            var report = StorageHardwareReportBuilder.Build(device);

            // Assert
            StringAssert.StartsWith(report, "Storage");

            StringAssert.Contains(report, "StorageDeviceNumber: 1"               );
            StringAssert.Contains(report, "CapacityGB: 2000"                     );
            StringAssert.Contains(report, "TotalPartitionFreeSpaceGB: 500"       );
            StringAssert.Contains(report, "TemperatureCelsius: 30"               );
            StringAssert.Contains(report, "HealthPercent: 92"                    );
            StringAssert.Contains(report, "HostReadsBytes: 1073741824000"        );
            StringAssert.Contains(report, "HostWritesBytes: 536870912000"        );
            StringAssert.Contains(report, "VendorID: 1234"                       );
            StringAssert.Contains(report, "DeviceID: 5678"                       );
            StringAssert.Contains(report, "Partition 1: "                        );
            StringAssert.Contains(report, "SmartAttributes: 29"                  );
            StringAssert.Contains(report, "SuccessfulOperations: StandardNvme"   );
            StringAssert.Contains(report, "PredictFailureVendorData: 010203"     );
            StringAssert.Contains(report, "IntelNvmeIdentifyControllerData: AABB");
            StringAssert.Contains(report, "IntelNvmeSmartLogData: CCDD"          );

            Assert.AreEqual(string.Empty, StorageHardwareReportBuilder.Build(null));
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts information.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="value">The value to use for assert information.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void AssertInformation(
            IReadOnlyList<IHardwareInformation> information,
            string name,
            HardwareInformationKind kind,
            string value,
            string rawValue)
        {
            var item = information.Single(entry => entry.Name == name);

            Assert.AreEqual(kind        , item.InformationKind);
            Assert.AreEqual(value       , item.Value          );
            Assert.AreEqual(rawValue    , item.RawValue       );
            Assert.AreEqual(string.Empty, item.Category       );
        }

        #endregion
    }
}
