// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Reporting;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Provider;
using BlackSharp.Hardware.Storage.StorageSpaces;

namespace BlackSharp.Hardware.Tests
{
    /// <summary>
    /// Verifies the behavior of hardware monitor storage builder.
    /// </summary>
    [TestClass]
    public sealed class HardwareMonitorStorageBuilderTests
    {
        #region Public

        /// <summary>
        /// Verifies that the builder opens a storage provider with the configured settings.
        /// </summary>
        [TestMethod]
        public void WithStorage_RegistersNonDriverProviderAndAppliesConfiguration()
        {
            // Arrange
            var builder                                      = new HardwareMonitorBuilder();
            bool configured                                  = false;
            StorageHardwareProviderOptions configuredOptions = null;

            var deviceAccess = new EmptyStorageDeviceAccess();

            // Act
            var returned = builder.WithStorage(options =>
            {
                configured                             = true;
                configuredOptions                      = options;
                options.DeviceAccess                   = deviceAccess;
                options.EnableHardwareChangeMonitoring = false;
                options.SmartUpdateCycleInterval       = 4;
            });

            builder.WithSensorLifecycle(options =>
                options.MissingValueRemovalThreshold = 6);

            using var monitor = builder.Open();
            var report        = monitor.GetReport(new HardwareReportOptions { IncludeSMBIOSData = false });

            // Assert
            StringAssert.Contains(report, "- Provider: Storage");

            Assert.IsEmpty(monitor.Hardware);

            Assert.AreEqual(1, deviceAccess.EnumerationCount);

            Assert.AreSame(builder, returned);

            Assert.IsTrue(configured);

            Assert.IsNotNull(configuredOptions);

            Assert.IsFalse(configuredOptions.EnableHardwareChangeMonitoring);
            Assert.AreEqual(4, configuredOptions.SmartUpdateCycleInterval                           );
            Assert.AreEqual(6, configuredOptions.SensorLifecycleOptions.MissingValueRemovalThreshold);
        }

        /// <summary>
        /// Verifies that parameterless with storage uses defaults and can be chained.
        /// </summary>
        [TestMethod]
        public void ParameterlessWithStorageUsesDefaultsAndCanBeChained()
        {
            // Arrange
            var builder = new HardwareMonitorBuilder();

            // Act and assert
            Assert.AreSame(builder, builder.WithStorage());

            var options = new StorageHardwareProviderOptions();

            Assert.IsTrue(options.EnableHardwareChangeMonitoring);

            Assert.AreEqual(
                StorageHardwareProviderOptions.DefaultSmartUpdateCycleInterval,
                options.SmartUpdateCycleInterval);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Counts enumeration requests and returns an empty disk snapshot.
        /// </summary>
        private sealed class EmptyStorageDeviceAccess : IStorageDeviceAccess
        {
            #region Properties

            /// <summary>
            /// Gets the number of enumeration requests.
            /// </summary>
            public int EnumerationCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<StorageDevice> GetDisks()
            {
                ++EnumerationCount;

                return Array.Empty<StorageDevice>();
            }

            /// <inheritdoc/>
            public IReadOnlyList<StoragePool> GetStoragePools(IReadOnlyList<StorageDevice> disks)
            {
                return Array.Empty<StoragePool>();
            }

            /// <inheritdoc/>
            public bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions, bool refreshSmartData)
            {
                return false;
            }

            /// <inheritdoc/>
            public IStorageTransferCounterReader CreateTransferCounterReader()
            {
                return null;
            }

            #endregion

            #region Events

            /// <summary>
            /// Ignores subscriptions as this source never reports topology changes.
            /// </summary>
            public event EventHandler<StorageDevicesChangedEventArgs> DevicesChanged
            {
                add
                {
                }
                remove
                {
                }
            }

            #endregion
        }

        #endregion
    }
}
