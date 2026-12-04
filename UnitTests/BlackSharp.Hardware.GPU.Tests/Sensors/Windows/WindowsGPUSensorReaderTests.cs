// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Windows;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Windows;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Windows
{
    /// <summary>
    /// Verifies Windows GPU counter selection and aggregation using scripted samples.
    /// </summary>
    [TestClass]
    public sealed class WindowsGPUSensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies engine and memory counter filtering by the adapter's LUID plus physical index.
        /// </summary>
        [TestMethod]
        public void ReaderAggregatesIndexedCountersForSelectedAdapter()
        {
            // Arrange
            var engine = new ScriptedQuery(
                new WindowsGPUPerformanceCounterValue("pid_1_luid_0xABCD1234_0x1_phys_2_engtype_3D", 55),
                new WindowsGPUPerformanceCounterValue("pid_2_luid_0xABCD1234_0x1_phys_2_engtype_3D", 60),
                new WindowsGPUPerformanceCounterValue("pid_3_luid_0xABCD1234_0x1_phys_2_engtype_Compute_0", 20),
                new WindowsGPUPerformanceCounterValue("pid_4_luid_0xABCD1234_0x1_phys_2_engtype_Copy", 15),
                new WindowsGPUPerformanceCounterValue("pid_5_luid_0xABCD1234_0x1_phys_2_engtype_VideoEncode", 10),
                new WindowsGPUPerformanceCounterValue("pid_6_luid_0xABCD1234_0x1_phys_2_engtype_Video Decode", 12),
                new WindowsGPUPerformanceCounterValue("pid_7_luid_0xABCD1234_0x1_phys_2_engtype_Video Codec", 8),
                new WindowsGPUPerformanceCounterValue("pid_8_luid_0xABCD1234_0x1_phys_2_engtype_Unknown", 5),
                new WindowsGPUPerformanceCounterValue("pid_9_luid_0xABCD1234_0x1_phys_1_engtype_3D", 99),
                new WindowsGPUPerformanceCounterValue("pid_10_luid_0xABCD1234_0x1_phys_2_engtype_Copy", -1),
                new WindowsGPUPerformanceCounterValue("pid_11_luid_0xABCD1234_0x2_phys_2_engtype_Copy", 99),
                new WindowsGPUPerformanceCounterValue(string.Empty, 100));

            var dedicated = new ScriptedQuery(
                new WindowsGPUPerformanceCounterValue("luid_0xABCD1234_0x1_phys_2_segment_0", 4_000_000),
                new WindowsGPUPerformanceCounterValue("luid_0xABCD1234_0x1_phys_2_segment_1", 2_000_000),
                new WindowsGPUPerformanceCounterValue("luid_0xABCD1234_0x1_phys_1_segment_0", 9_000_000),
                new WindowsGPUPerformanceCounterValue("luid_0xABCD1234_0x2_phys_2_segment_2", 9_000_000),
                new WindowsGPUPerformanceCounterValue("luid_0xABCD1234_0x1_phys_2_segment_2", -1));

            var shared = new ScriptedQuery(
                new WindowsGPUPerformanceCounterValue("luid_0xABCD1234_0x1_phys_2_segment_0", 1_000_000));

            var adapter = new WindowsGPUAdapterIdentity(0xABCD123400000001, 2);
            using var reader = new WindowsGPUSensorReader(engine, dedicated, shared, adapter, false);

            // Act
            var snapshot = reader.Read(9);

            // Assert
            Assert.AreEqual(100.0, snapshot.CoreLoad             );
            Assert.AreEqual(100.0, snapshot.ThreeDLoad           );
            Assert.AreEqual(20.0 , snapshot.ComputeLoad          );
            Assert.AreEqual(15.0 , snapshot.CopyLoad             );
            Assert.AreEqual(20.0 , snapshot.VideoDecodeLoad      );
            Assert.AreEqual(10.0 , snapshot.VideoEncodeLoad      );
            Assert.AreEqual(6.0  , snapshot.DedicatedMemoryUsedMB);
            Assert.AreEqual(1.0  , snapshot.SharedMemoryUsedMB   );
        }

        /// <summary>
        /// Verifies that counters with no usable adapter identity are ignored.
        /// The reader releases all three queries on disposal and returns no readings afterward.
        /// Its constructor rejects null queries.
        /// </summary>
        [TestMethod]
        public void ReaderIgnoresUnidentifiedCountersAndDisposesQueries()
        {
            // Arrange
            var engine = new ScriptedQuery(
                new WindowsGPUPerformanceCounterValue("engtype_Compute", 25),
                new WindowsGPUPerformanceCounterValue("Copy", 10),
                new WindowsGPUPerformanceCounterValue("Video Encode", 8),
                new WindowsGPUPerformanceCounterValue("VideoDecode", 7),
                new WindowsGPUPerformanceCounterValue(string.Empty, 1),
                new WindowsGPUPerformanceCounterValue("phys_999999999999999999999_engtype_3D", 1),
                new WindowsGPUPerformanceCounterValue(null, -1));

            var dedicated = new ScriptedQuery(new WindowsGPUPerformanceCounterValue("segment_0", 500_000));
            var shared    = new ScriptedQuery();
            var reader    = new WindowsGPUSensorReader(engine, dedicated, shared);

            // Act
            var snapshot = reader.Read(99);

            // Assert
            Assert.IsFalse(snapshot.HasAnyValue);

            // Act
            reader.Dispose();
            reader.Dispose();

            // Assert
            Assert.IsTrue(engine.Disposed);
            Assert.IsTrue(dedicated.Disposed);
            Assert.IsTrue(shared.Disposed);

            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.ThrowsExactly<ArgumentNullException>(() => new WindowsGPUSensorReader(null, dedicated, shared));
            Assert.ThrowsExactly<ArgumentNullException>(() => new WindowsGPUSensorReader(engine, null, shared));
            Assert.ThrowsExactly<ArgumentNullException>(() => new WindowsGPUSensorReader(engine, dedicated, null));
        }

        /// <summary>
        /// Verifies an empty snapshot when two logical adapters share the requested physical index.
        /// </summary>
        [TestMethod]
        public void ReaderRejectsAmbiguousPhysicalIndex()
        {
            // Arrange
            var engine    = new ScriptedQuery(new WindowsGPUPerformanceCounterValue("pid_1_luid_0x0_0x1_phys_0_engtype_3D", 35));
            var dedicated = new ScriptedQuery(new WindowsGPUPerformanceCounterValue("luid_0x0_0x2_phys_0", 4_000_000));

            using var reader = new WindowsGPUSensorReader(engine, dedicated, new ScriptedQuery());

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.IsFalse(snapshot.HasAnyValue);
        }

        /// <summary>
        /// Verifies an empty snapshot for an unresolved Windows adapter with inference disabled.
        /// </summary>
        [TestMethod]
        public void ReaderDoesNotGuessAnUnresolvedIdentity()
        {
            // Arrange
            var engine = new ScriptedQuery(new WindowsGPUPerformanceCounterValue("pid_1_luid_0x0_0x1_phys_0_engtype_3D", 35));
            using var reader = new WindowsGPUSensorReader(engine, new ScriptedQuery(), new ScriptedQuery(), null, false);

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.IsFalse(snapshot.HasAnyValue);
        }

        /// <summary>
        /// Verifies complete instance ID and driver key matches for WDDM registry paths.
        /// </summary>
        [TestMethod]
        public void WddmRegistryKeysResolveTheFullDeviceIdentity()
        {
            // Arrange
            const string instance    = @"PCI\VEN_8086&DEV_1234\3&9&0&10";
            const string hardwareKey = @"\REGISTRY\MACHINE\SYSTEM\ControlSet001\Enum\PCI\VEN_8086&DEV_1234\3&9&0&10\Device Parameters";
            const string driver      = @"{4d36e968-e325-11ce-bfc1-08002be10318}\0001";
            const string softwareKey = @"\REGISTRY\MACHINE\SYSTEM\ControlSet001\Control\Class\{4D36E968-E325-11CE-BFC1-08002BE10318}\0001";

            // Act
            var hardwareMatches            = WindowsWddmAdapterDiscovery.MatchesPnpKey(hardwareKey, instance, @"\Enum\");
            var softwareMatches            = WindowsWddmAdapterDiscovery.MatchesPnpKey(softwareKey, driver, @"\Control\Class\");
            var neighboringInstanceMatches = WindowsWddmAdapterDiscovery.MatchesPnpKey(hardwareKey, instance + "0", @"\Enum\");

            // Assert
            Assert.IsTrue(hardwareMatches);
            Assert.IsTrue(softwareMatches);
            Assert.IsFalse(neighboringInstanceMatches);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies fixed GPU counter samples and records disposal.
        /// </summary>
        sealed class ScriptedQuery : IWindowsGPUPerformanceCounterQuery
        {
            #region Constructor

            /// <summary>
            /// Initializes a query that returns the supplied samples.
            /// </summary>
            /// <param name="values">The counter samples returned by each read.</param>
            public ScriptedQuery(params WindowsGPUPerformanceCounterValue[] values)
            {
                _values = values;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the counter samples returned by each read.
            /// </summary>
            readonly IReadOnlyList<WindowsGPUPerformanceCounterValue> _values;

            #endregion

            #region Properties

            /// <summary>
            /// Gets whether the query has been disposed.
            /// </summary>
            public bool Disposed { get; private set; }

            #endregion

            #region Public

            /// <summary>
            /// Marks the query as disposed.
            /// </summary>
            public void Dispose()
            {
                Disposed = true;
            }

            /// <summary>
            /// Returns the configured counter samples.
            /// </summary>
            /// <returns>The samples supplied to the constructor.</returns>
            public IReadOnlyList<WindowsGPUPerformanceCounterValue> ReadValues()
            {
                return _values;
            }

            #endregion
        }

        #endregion
    }
}
