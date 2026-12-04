// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Provider;

namespace BlackSharp.Hardware.Storage.Tests.Hardware
{
    /// <summary>
    /// Verifies the behavior of storage hardware.
    /// </summary>
    [TestClass]
    public sealed class StorageHardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies that constructor publishes identity information state sensors and report.
        /// </summary>
        [TestMethod]
        public void Constructor_PublishesIdentityInformationStateSensorsAndReport()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();
            var access = new FakeStorageDeviceAccess();

            // Act
            var hardware = new StorageHardware(device, access, new StorageHardwareProviderOptions());

            // Assert
            Assert.AreEqual(HardwareType.Storage    , hardware.HardwareType);
            Assert.AreEqual("BlackSharp Test NVMe 1", hardware.Name        );
            Assert.AreEqual("BlackSharp"            , hardware.Manufacturer);
            Assert.AreEqual("Test NVMe 1"           , hardware.Model       );
            Assert.AreEqual("SERIAL-1"              , hardware.SerialNumber);

            StringAssert.StartsWith(hardware.ID, "Storage/INSTANCE_STORAGE_DISK_VEN_BLACKSHARP_DEV_TEST_1");

            Assert.AreEqual(0, hardware.Controls.Count   );
            Assert.AreEqual(0, hardware.SubHardware.Count);

            Assert.IsTrue(hardware.LastRefreshSucceeded);

            AssertInformation(hardware.Information, "Serial Number"       , "SERIAL-1");
            AssertInformation(hardware.Information, "Firmware Version"    , "FW1.2"   );
            AssertInformation(hardware.Information, "Interface"           , "Nvme"    );
            AssertInformation(hardware.Information, "Capacity"            , "2000 GB" );
            AssertInformation(hardware.Information, "Warning Temperature" , "70 °C"   );
            AssertInformation(hardware.Information, "Critical Temperature", "75 °C"   );

            AssertSensor(hardware.Sensors, "Temperature"      , SensorType.Temperature, "°C", 30               );
            AssertSensor(hardware.Sensors, "Remaining Life"   , SensorType.Level      , "%" , 92               );
            AssertSensor(hardware.Sensors, "Free Space"       , SensorType.Capacity   , "B" , 500_000_000_000  );
            AssertSensor(hardware.Sensors, "Total Host Reads" , SensorType.Data       , "B" , 1_073_741_824_000);
            AssertSensor(hardware.Sensors, "Total Host Writes", SensorType.Data       , "B" , 536_870_912_000  );

            AssertState(hardware.State, "Health Status", "Good" );
            AssertState(hardware.State, "Power-On Time", "482 h");

            var partitions = hardware.State.Single(item => item.Name == "Partitions");

            Assert.AreEqual(2            , partitions.Children.Count  );
            Assert.AreEqual("Partition 1", partitions.Children[0].Name);

            Assert.IsTrue(partitions.Children[0].Children.Any(item => item.Name == "Drive Letter" && item.Value == "C:"));

            var attributes = hardware.State.Single(item => item.Name == "SMART Attributes");

            Assert.AreEqual(device.SmartAttributes.Count, attributes.Children.Count);

            var report = hardware.GetReport();

            StringAssert.Contains(report, "Storage"                            );
            StringAssert.Contains(report, "DisplayName: BlackSharp Test NVMe 1");
            StringAssert.Contains(report, "Controller: "                       );
            StringAssert.Contains(report, "Partitions: 2"                      );
            StringAssert.Contains(report, "NvmeSmartLogDataLength: 512"        );
            StringAssert.Contains(report, "Synthetic full probe succeeded"     );
        }

        /// <summary>
        /// Verifies that constructor validates dependencies and stable identity.
        /// </summary>
        [TestMethod]
        public void Constructor_ValidatesDependenciesAndStableIdentity()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new StorageHardware(null, access, null));
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new StorageHardware(StorageTestData.CreateDevice(), null, null));
            Assert.ThrowsExactly<ArgumentException>(
                () => new StorageHardware(new StorageDevice(), access, null));
        }

        /// <summary>
        /// Verifies that identity fallbacks and ID sanitization are deterministic.
        /// </summary>
        [TestMethod]
        public void IdentityFallbacksAndIDSanitizationAreDeterministic()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            var byDiskNumber = new StorageDevice
            {
                StorageDeviceNumber = 42,
                DisplayName         = "Disk",
            };

            var bySerial = new StorageDevice
            {
                SerialNumber = " serial / 1 ",
                ProductName  = "Model X",
            };

            var diskHardware   = new StorageHardware(byDiskNumber, access, null);
            var serialHardware = new StorageHardware(bySerial    , access, null);

            // Act and assert
            Assert.AreEqual("Storage/DISK_42"                  , diskHardware.ID  );
            Assert.AreEqual("Storage/SERIAL_SERIAL___1_MODEL_X", serialHardware.ID);
        }

        /// <summary>
        /// Verifies that snapshot is deep cloned and different identity is rejected.
        /// </summary>
        [TestMethod]
        public void SnapshotIsDeepClonedAndDifferentIdentityIsRejected()
        {
            // Act
            var source = StorageTestData.CreateDevice();

            var hardware = new StorageHardware(source, new FakeStorageDeviceAccess(), null);

            var snapshot = hardware.Snapshot;

            snapshot.DisplayName                 = "Changed";
            snapshot.Controller.Name             = "Changed controller";
            snapshot.Partitions[0].DriveLetter   = 'Z';
            snapshot.SmartAttributes[0].RawValue = 999;
            snapshot.Nvme.SmartLogData[0]        = 0xFF;

            var second = hardware.Snapshot;

            // Assert
            Assert.AreEqual("BlackSharp Test NVMe 1", second.DisplayName              );
            Assert.AreEqual("Test NVMe Controller"  , second.Controller.Name          );
            Assert.AreEqual('C'                     , second.Partitions[0].DriveLetter);

            Assert.AreNotEqual((ulong)999, second.SmartAttributes[0].RawValue);

            Assert.AreEqual((byte)0, second.Nvme.SmartLogData[0]);

            Assert.ThrowsExactly<ArgumentException>(
                () => hardware.ApplySnapshot(StorageTestData.CreateDevice(2)));
            Assert.ThrowsExactly<ArgumentNullException>(
                () => hardware.ApplySnapshot(null));
        }

        /// <summary>
        /// Verifies that the configured SMART cycle preserves state rows between scheduled reads.
        /// </summary>
        [TestMethod]
        public void Refresh_ReusesStateUntilTheNextSmartRead()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess();

            access.RefreshAction = (device, call) =>
            {
                if (call.RefreshSmartData)
                {
                    device.Partitions[0].AvailableFreeSpaceBytes = 350UL * StorageTestData.Gigabyte;

                    var log = StorageTestData.CreateNvmeSmartLog(percentageUsed: 20);

                    device.Nvme.SmartLogData = log;

                    NvmeSmartLogParser.ApplySmartLog(device, log);
                }
            };

            var device = StorageTestData.CreateDevice();
            device.PartitionsLastCheckedUtc = DateTime.UtcNow;

            var hardware = new StorageHardware(
                device,
                access,
                new StorageHardwareProviderOptions
                {
                    SmartUpdateCycleInterval = 2,
                });

            var initialState = hardware.State;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(1, access.RefreshCalls.Count);

            Assert.IsFalse(access.RefreshCalls[0].RefreshProbeData);

            Assert.IsFalse(access.RefreshCalls[0].RefreshPartitions);

            Assert.IsFalse(access.RefreshCalls[0].RefreshSmartData);

            Assert.AreSame(initialState, hardware.State);

            AssertSensor(hardware.Sensors, "Free Space"    , SensorType.Capacity, "B", 500_000_000_000);
            AssertSensor(hardware.Sensors, "Remaining Life", SensorType.Level   , "%", 92             );

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(2, access.RefreshCalls.Count);

            Assert.IsTrue(access.RefreshCalls[1].RefreshProbeData);
            Assert.IsFalse(access.RefreshCalls[1].RefreshPartitions);
            Assert.IsTrue(access.RefreshCalls[1].RefreshSmartData);

            Assert.AreNotSame(initialState, hardware.State);

            AssertSensor(hardware.Sensors, "Free Space"    , SensorType.Capacity, "B", 450_000_000_000);
            AssertSensor(hardware.Sensors, "Remaining Life", SensorType.Level   , "%", 80             );

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(access.RefreshCalls[2].RefreshSmartData);
        }

        /// <summary>
        /// Verifies that refresh failure marks sensors missing and recovery restores them.
        /// </summary>
        [TestMethod]
        public void Refresh_FailureMarksSensorsMissingAndRecoveryRestoresThem()
        {
            // Arrange
            var access = new FakeStorageDeviceAccess { ThrowOnRefresh = true };

            var hardware = new StorageHardware(
                StorageTestData.CreateDevice(),
                access,
                new StorageHardwareProviderOptions
                {
                    SensorLifecycleOptions = new SensorLifecycleOptions
                    {
                        MissingValueRemovalThreshold = 2,
                    },
                });

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.LastRefreshSucceeded);

            Assert.AreEqual(5, hardware.Sensors.Count);

            Assert.IsTrue(hardware.Sensors.All(sensor => !sensor.Value.HasValue));

            hardware.Refresh();

            Assert.AreEqual(0, hardware.Sensors.Count);

            access.ThrowOnRefresh = false;

            hardware.Refresh();

            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(5, hardware.Sensors.Count);

            Assert.IsTrue(hardware.Sensors.All(sensor => sensor.Value.HasValue));
        }

        /// <summary>
        /// Verifies that provider options clone deep copies lifecycle and validation rejects zero cycle.
        /// </summary>
        [TestMethod]
        public void Clone_ProviderOptionsDeepCopiesLifecycleAndValidatesCycle()
        {
            // Arrange
            var options = new StorageHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring = false,
                SmartUpdateCycleInterval       = 7,
                SensorLifecycleOptions = new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 4,
                },
            };

            // Act
            var clone = options.Clone();

            // Assert
            Assert.AreNotSame(options                       , clone                       );
            Assert.AreNotSame(options.SensorLifecycleOptions, clone.SensorLifecycleOptions);

            Assert.IsFalse(clone.EnableHardwareChangeMonitoring);

            Assert.AreEqual(7, clone.SmartUpdateCycleInterval                           );
            Assert.AreEqual(4, clone.SensorLifecycleOptions.MissingValueRemovalThreshold);

            options.SensorLifecycleOptions = null;

            Assert.IsNotNull(options.Clone().SensorLifecycleOptions);

            options.SmartUpdateCycleInterval = 0;

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>
        /// Verifies that storage sensor normalizes null constructor values.
        /// </summary>
        [TestMethod]
        public void StorageSensor_ConstructorDefaults()
        {
            // Arrange
            var sensor = new StorageSensor(null, null, SensorType.Other, null)
            {
                Value = 12.5,
            };

            // Act and assert
            Assert.AreEqual(string.Empty    , sensor.ID        );
            Assert.AreEqual(string.Empty    , sensor.Name      );
            Assert.AreEqual(string.Empty    , sensor.Unit      );
            Assert.AreEqual(SensorType.Other, sensor.SensorType);
            Assert.AreEqual(12.5            , sensor.Value     );
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts information.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        private static void AssertInformation(IReadOnlyList<IHardwareInformation> information, string name, string expectedValue)
        {
            Assert.AreEqual(expectedValue, information.Single(item => item.Name == name).Value);
        }

        /// <summary>
        /// Asserts sensor.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        private static void AssertSensor(
            IReadOnlyList<ISensor> sensors,
            string name,
            SensorType type,
            string unit,
            double expectedValue)
        {
            var sensor = sensors.Single(item => item.Name == name);

            Assert.AreEqual(type, sensor.SensorType);
            Assert.AreEqual(unit, sensor.Unit      );
            Assert.AreEqual(expectedValue, sensor.Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts state.
        /// </summary>
        /// <param name="state">The state used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        private static void AssertState(IReadOnlyList<IHardwareState> state, string name, string expectedValue)
        {
            Assert.AreEqual(expectedValue, state.Single(item => item.Name == name).Value);
        }

        #endregion
    }
}
