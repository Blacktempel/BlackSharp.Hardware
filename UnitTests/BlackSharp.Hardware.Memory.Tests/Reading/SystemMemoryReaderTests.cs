// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Provider;
using BlackSharp.Hardware.Memory.Reading;

namespace BlackSharp.Hardware.Memory.Tests.Reading
{
    /// <summary>
    /// Verifies Linux memory-info parsing independently of the operating system running the test.
    /// </summary>
    [TestClass]
    public sealed class SystemMemoryReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies the hardware model and provider through a deterministic system-memory reader.
        /// </summary>
        [TestMethod]
        public void SystemMemoryCanBeExposedAsHardwareWithoutReadingTheHost()
        {
            // Arrange
            var snapshot = new SystemMemorySnapshot(
                16UL * 1024 * 1024 * 1024,
                 6UL * 1024 * 1024 * 1024,
                24UL * 1024 * 1024 * 1024,
                12UL * 1024 * 1024 * 1024,
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            var reader = new TestSystemMemoryReader(snapshot);

            // Act and assert
            Assert.IsTrue(snapshot.HasAnyData);

            var hardware = new SystemMemoryHardware(reader);

            Assert.IsTrue(hardware.Sensors.Count > 0);
            Assert.IsFalse(string.IsNullOrWhiteSpace(hardware.GetReport()));

            hardware.Refresh();

            var provider = new SystemMemoryHardwareProvider(reader, null);
            int changes  = 0;
            provider.HardwareChanged += (_, __) => ++changes;

            Assert.AreEqual(1, provider.DiscoverSystemMemoryHardware().Count);
            Assert.AreEqual(1, provider.DiscoverHardware().Count);
            Assert.AreEqual(1, provider.Hardware.Count);
            Assert.AreEqual(0, changes);
        }

        /// <summary>
        /// Verifies that a synthetic meminfo file produces separate physical and swap byte totals.
        /// </summary>
        [TestMethod]
        public void LinuxSnapshotSeparatesPhysicalMemoryFromSwap()
        {
            // Arrange
            var path = Path.GetTempFileName();

            try
            {
                File.WriteAllLines(path, new[]
                {
                    "MemTotal: 2048 kB",
                    "MemFree: 256 kB",
                    "MemAvailable: 768 kB",
                    "SwapTotal: 1024 kB",
                    "SwapFree: 1000 kB",
                });

                // Act
                var success = SystemMemoryReader.TryReadLinux(path, out var snapshot);
                File.Delete(path);
                var missing = SystemMemoryReader.TryReadLinux(path, out var missingSnapshot);

                // Assert
                Assert.IsTrue(success);
                Assert.AreEqual(2048UL * 1024, snapshot.PhysicalTotalBytes);
                Assert.AreEqual(768UL * 1024, snapshot.PhysicalFreeBytes);
                Assert.AreEqual(1024UL * 1024, snapshot.VirtualTotalBytes);
                Assert.AreEqual(1000UL * 1024, snapshot.VirtualFreeBytes);
                Assert.IsFalse(missing);
                Assert.IsNull(missingSnapshot);
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Verifies valid, malformed, unit-less, and duplicate Linux memory-info fields.
        /// </summary>
        [TestMethod]
        public void ParseLinuxMemoryInfo_MixedInput_ReturnsNumericFields()
        {
            // Act and assert
            var values = SystemMemoryReader.ParseLinuxMemoryInfo(
                new string[]
                {
                    "MemTotal: 1000 kB",
                    "MemFree: 100 kB",
                    "Buffers: 20 kB",
                    "Cached: 300 kB",
                    "SReclaimable: 40 kB",
                    "Shmem: 10 kB",
                    "Unitless: 7",
                    "Malformed",
                    ": 20 kB",
                    "Invalid: banana kB",
                    "MemFree: 110 kB",
                });

            Assert.AreEqual((ulong)1000, values["MemTotal"]);
            Assert.AreEqual((ulong)110 , values["MemFree"] );
            Assert.AreEqual((ulong)7   , values["Unitless"]);

            Assert.IsFalse(values.ContainsKey("Invalid"));

            var empty = SystemMemoryReader.ParseLinuxMemoryInfo(null);

            Assert.AreEqual(0, empty.Count);
        }

        /// <summary>
        /// Verifies modern and legacy Linux free-memory calculations.
        /// </summary>
        [TestMethod]
        public void GetLinuxPhysicalFreeBytes_ModernAndLegacyFields_AreCalculated()
        {
            // Arrange
            var modern = new Dictionary<string, ulong>
            {
                { "MemAvailable", 500 },
                { "MemFree", 1 },
            };

            // Act and assert
            Assert.AreEqual((ulong)512000, SystemMemoryReader.GetLinuxPhysicalFreeBytes(modern));

            var legacy = new Dictionary<string, ulong>
            {
                { "MemFree", 100 },
                { "Buffers", 20 },
                { "Cached", 300 },
                { "SReclaimable", 40 },
                { "Shmem", 10 },
            };

            Assert.AreEqual((ulong)460800, SystemMemoryReader.GetLinuxPhysicalFreeBytes(legacy));

            var excessiveShared = new Dictionary<string, ulong>
            {
                { "MemFree", 5 },
                { "Shmem", 10 },
            };

            Assert.AreEqual((ulong)5120, SystemMemoryReader.GetLinuxPhysicalFreeBytes(excessiveShared));

            Assert.IsNull(SystemMemoryReader.GetLinuxPhysicalFreeBytes(new Dictionary<string, ulong>()));
            Assert.IsNull(SystemMemoryReader.GetMemInfoBytes(legacy, "Missing"));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Returns a deterministic system-memory snapshot for tests.
        /// </summary>
        sealed class TestSystemMemoryReader : ISystemMemoryReader
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestSystemMemoryReader"/> class.
            /// </summary>
            /// <param name="snapshot">The snapshot returned by the reader.</param>
            public TestSystemMemoryReader(SystemMemorySnapshot snapshot)
            {
                _snapshot = snapshot;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the snapshot returned by this reader.
            /// </summary>
            readonly SystemMemorySnapshot _snapshot;

            #endregion

            #region Public

            /// <inheritdoc/>
            public SystemMemorySnapshot Read()
            {
                return _snapshot;
            }

            #endregion
        }

        #endregion
    }
}
