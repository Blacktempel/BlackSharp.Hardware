// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Provider;
using System.Diagnostics;

namespace BlackSharp.Hardware.Storage.Tests.Hardware
{
    /// <summary>
    /// Verifies the storage throughput sensor lifecycle and byte rates.
    /// </summary>
    [TestClass]
    public sealed class StorageTransferRateTests
    {
        #region Public

        /// <summary>
        /// Verifies that ordinary refreshes publish byte rates after two samples.
        /// Checks the readings for a subsequent idle interval.
        /// </summary>
        [TestMethod]
        public void RefreshPublishesRatesBetweenSamplesWithoutRequestingSmart()
        {
            // Arrange
            var reader = new TestTransferCounterReader(
                new StorageTransferCounters(500, 300, 0),
                new StorageTransferCounters(900, 500, Stopwatch.Frequency * 2),
                new StorageTransferCounters(900, 500, Stopwatch.Frequency * 3));

            var access = new FakeStorageDeviceAccess { TransferCounterReader = reader };

            var hardware = new StorageHardware(StorageTestData.CreateDevice(), access,
                new StorageHardwareProviderOptions { SmartUpdateCycleInterval = 10 });

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(hardware.Sensors.Any(sensor => sensor.SensorType == SensorType.Throughput));

            // Act
            hardware.Refresh();

            // Assert
            var read  = GetTransferSensor(hardware, "ReadRate" );
            var write = GetTransferSensor(hardware, "WriteRate");

            Assert.AreEqual(HardwareUnits.BytesPerSecond, read .Unit);
            Assert.AreEqual(HardwareUnits.BytesPerSecond, write.Unit);
            Assert.AreEqual(200d, read .Value);
            Assert.AreEqual(100d, write.Value);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(0d, read .Value);
            Assert.AreEqual(0d, write.Value);

            Assert.HasCount(3, access.RefreshCalls);
            Assert.IsFalse(access.RefreshCalls.Any(call => call.RefreshSmartData));
        }

        /// <summary>
        /// Verifies that a reset or failed read clears both current rates.
        /// </summary>
        [TestMethod]
        public void ResetAndFailedReadRequireANewMeasurementInterval()
        {
            // Arrange
            var reader = new TestTransferCounterReader(
                new StorageTransferCounters(100, 200, 0),
                new StorageTransferCounters(200, 400, Stopwatch.Frequency),
                new StorageTransferCounters(10,  410, Stopwatch.Frequency * 2),
                new StorageTransferCounters(30,  440, Stopwatch.Frequency * 3),
                null,
                new StorageTransferCounters(40,  450, Stopwatch.Frequency * 5),
                new StorageTransferCounters(80,  470, Stopwatch.Frequency * 7));

            var hardware = new StorageHardware(StorageTestData.CreateDevice(),
                new FakeStorageDeviceAccess { TransferCounterReader = reader }, null);

            hardware.Refresh();
            hardware.Refresh();

            var read  = GetTransferSensor(hardware, "ReadRate");
            var write = GetTransferSensor(hardware, "WriteRate");

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsNull(read .Value);
            Assert.IsNull(write.Value);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(20d, read .Value);
            Assert.AreEqual(30d, write.Value);

            // Act
            hardware.Refresh();
            var readAfterFailure  = read .Value;
            var writeAfterFailure = write.Value;
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.IsNull(readAfterFailure);
            Assert.IsNull(writeAfterFailure);
            Assert.IsNull(read .Value);
            Assert.IsNull(write.Value);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(20d, read .Value);
            Assert.AreEqual(10d, write.Value);
        }

        /// <summary>
        /// Verifies that a remapped disk number invalidates prior throughput samples.
        /// </summary>
        [TestMethod]
        public void RediscoveryDoesNotCombineSamplesAcrossDiskNumbers()
        {
            // Arrange
            var device = StorageTestData.CreateDevice();

            var reader = new TestTransferCounterReader(
                new StorageTransferCounters(100,  200,  0),
                new StorageTransferCounters(200,  400,  Stopwatch.Frequency),
                new StorageTransferCounters(5000, 9900, Stopwatch.Frequency * 2),
                new StorageTransferCounters(5300, 9920, Stopwatch.Frequency * 3));

            var hardware = new StorageHardware(device, new FakeStorageDeviceAccess { TransferCounterReader = reader }, null);

            hardware.Refresh();
            hardware.Refresh();

            var read  = GetTransferSensor(hardware, "ReadRate");
            var write = GetTransferSensor(hardware, "WriteRate");

            // Act
            device.StorageDeviceNumber = 2;
            hardware.ApplySnapshot(device);

            // Assert
            Assert.IsNull(read .Value);
            Assert.IsNull(write.Value);

            // Act
            hardware.Refresh();
            var readAfterRemapping  = read .Value;
            var writeAfterRemapping = write.Value;
            hardware.Refresh();

            // Assert
            Assert.IsNull(readAfterRemapping);
            Assert.IsNull(writeAfterRemapping);
            Assert.AreEqual(300d, read .Value);
            Assert.AreEqual(20d , write.Value);
        }

        #endregion

        #region Private

        /// <summary>
        /// Finds the throughput sensor with the supplied ID suffix.
        /// </summary>
        /// <param name="hardware">The tested storage hardware.</param>
        /// <param name="suffix">The final segment of the sensor ID.</param>
        /// <returns>The matching sensor.</returns>
        private static ISensor GetTransferSensor(StorageHardware hardware, string suffix)
        {
            return hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Throughput
                && sensor.ID.EndsWith("/" + suffix, StringComparison.Ordinal));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies a scripted sequence of counter samples.
        /// </summary>
        private sealed class TestTransferCounterReader : IStorageTransferCounterReader
        {
            #region Constructor

            /// <summary>
            /// Initializes the reader with the supplied counter samples.
            /// </summary>
            /// <param name="samples">The samples in polling order. A null sample simulates a failed read.</param>
            internal TestTransferCounterReader(params StorageTransferCounters?[] samples)
            {
                _samples = new Queue<StorageTransferCounters?>(samples);
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the counter samples that have not been read.
            /// </summary>
            private readonly Queue<StorageTransferCounters?> _samples;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryRead(StorageDevice device, out StorageTransferCounters counters)
            {
                var sample = _samples.Dequeue();
                counters   = sample.GetValueOrDefault();

                return sample.HasValue;
            }

            #endregion
        }

        #endregion
    }
}
