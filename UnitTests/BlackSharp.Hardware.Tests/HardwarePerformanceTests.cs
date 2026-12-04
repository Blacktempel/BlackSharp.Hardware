// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Tests
{
    /// <summary>
    /// Verifies the shared performance-measurement and provider lifecycle helpers.
    /// </summary>
    [TestClass]
    public sealed class HardwarePerformanceTests
    {
        #region Public

        /// <summary>
        /// Verifies that every sensor identifier factory applies its declared prefix.
        /// </summary>
        [TestMethod]
        public void SensorIdentifierFactoriesApplyTheirPrefixes()
        {
            // Arrange
            var factories = new SensorIDFactory[]
            {
                new SensorIDFactory(HardwareSensorID.AlarmPrefix      , HardwareSensorID.Alarm      ),
                new SensorIDFactory(HardwareSensorID.ClockPrefix      , HardwareSensorID.Clock      ),
                new SensorIDFactory(HardwareSensorID.CurrentPrefix    , HardwareSensorID.Current    ),
                new SensorIDFactory(HardwareSensorID.DataPrefix       , HardwareSensorID.Data       ),
                new SensorIDFactory(HardwareSensorID.DutyPrefix       , HardwareSensorID.Duty       ),
                new SensorIDFactory(HardwareSensorID.EnergyPrefix     , HardwareSensorID.Energy     ),
                new SensorIDFactory(HardwareSensorID.FanPrefix        , HardwareSensorID.Fan        ),
                new SensorIDFactory(HardwareSensorID.FaultPrefix      , HardwareSensorID.Fault      ),
                new SensorIDFactory(HardwareSensorID.FlowPrefix       , HardwareSensorID.Flow       ),
                new SensorIDFactory(HardwareSensorID.LevelPrefix      , HardwareSensorID.Level      ),
                new SensorIDFactory(HardwareSensorID.LoadPrefix       , HardwareSensorID.Load       ),
                new SensorIDFactory(HardwareSensorID.ModePrefix       , HardwareSensorID.Mode       ),
                new SensorIDFactory(HardwareSensorID.NoisePrefix      , HardwareSensorID.Noise      ),
                new SensorIDFactory(HardwareSensorID.OtherPrefix      , HardwareSensorID.Other      ),
                new SensorIDFactory(HardwareSensorID.PhysicalPrefix   , HardwareSensorID.Physical   ),
                new SensorIDFactory(HardwareSensorID.PMTPrefix        , HardwareSensorID.PMT        ),
                new SensorIDFactory(HardwareSensorID.PowerPrefix      , HardwareSensorID.Power      ),
                new SensorIDFactory(HardwareSensorID.PressurePrefix   , HardwareSensorID.Pressure   ),
                new SensorIDFactory(HardwareSensorID.ResidencyPrefix  , HardwareSensorID.Residency  ),
                new SensorIDFactory(HardwareSensorID.SensorPrefix     , HardwareSensorID.Sensor     ),
                new SensorIDFactory(HardwareSensorID.StatusPrefix     , HardwareSensorID.Status     ),
                new SensorIDFactory(HardwareSensorID.TemperaturePrefix, HardwareSensorID.Temperature),
                new SensorIDFactory(HardwareSensorID.ThroughputPrefix , HardwareSensorID.Throughput ),
                new SensorIDFactory(HardwareSensorID.TimePrefix       , HardwareSensorID.Time       ),
                new SensorIDFactory(HardwareSensorID.VoltagePrefix    , HardwareSensorID.Voltage    ),
                new SensorIDFactory(HardwareSensorID.VolumePrefix     , HardwareSensorID.Volume     ),
                new SensorIDFactory(HardwareSensorID.VirtualPrefix    , HardwareSensorID.Virtual    ),
            };

            // Act and assert
            // Verify that each factory adds its expected prefix to the same input.
            foreach (var factory in factories)
            {
                var result = factory.Factory("Value");

                Assert.AreEqual(factory.Prefix + "Value", result);
            }
        }

        /// <summary>
        /// Verifies argument validation, exception recording, and optional collection behavior.
        /// </summary>
        [TestMethod]
        public void PerformanceCollectorHandlesAllExecutionPaths()
        {
            // Arrange
            var collector = new HardwarePerformanceMeasurementCollector();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => collector.Add(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => collector.Measure<int>("Null", null));
            Assert.ThrowsExactly<ArgumentNullException>(() => collector.Measure("Null", (Action)null));
            Assert.ThrowsExactly<ArgumentNullException>(() => collector.MeasureOptional<int>("Null", null));
            Assert.ThrowsExactly<ArgumentNullException>(() => collector.MeasureOptional("Null", (Action)null));

            collector.AddRange(null);
            collector.AddRange(new HardwarePerformanceMeasurement[]
            {
                null,
                new("Added", 3),
            });

            Assert.AreEqual(42, collector.Measure("Function", () => 42));

            bool actionCalled = false;
            collector.Measure("Action", () => actionCalled = true);

            Assert.IsTrue(actionCalled);

            Assert.ThrowsExactly<InvalidOperationException>(
                () => collector.Measure("ThrowingFunction", (Func<int>)(() => throw new InvalidOperationException())));
            Assert.ThrowsExactly<InvalidOperationException>(
                () => collector.Measure("ThrowingAction", (Action)(() => throw new InvalidOperationException())));

            HardwarePerformanceMeasurementCollector optionalCollector = null;

            Assert.AreEqual(7, optionalCollector.MeasureOptional("OptionalFunction", () => 7));

            optionalCollector.MeasureOptional("OptionalAction", () => actionCalled = false);

            Assert.IsFalse(actionCalled);

            Assert.AreEqual(8, collector.MeasureOptional("CollectedFunction", () => 8));

            collector.MeasureOptional("CollectedAction", () => actionCalled = true);

            Assert.IsTrue(actionCalled);

            Assert.IsGreaterThanOrEqualTo(7, collector.Snapshot().Count);

            collector.Clear();

            Assert.IsEmpty(collector.Snapshot());
        }

        /// <summary>
        /// Verifies measurement normalization, validation, and formatting.
        /// </summary>
        [TestMethod]
        public void PerformanceMeasurementNormalizesAndFormatsValues()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentException>(() => new HardwarePerformanceMeasurement(null, 1));
            Assert.ThrowsExactly<ArgumentException>(() => new HardwarePerformanceMeasurement(" ", 1));

            var fromTicks = new HardwarePerformanceMeasurement("Elapsed", TimeSpan.FromMilliseconds(5));
            var negative  = new HardwarePerformanceMeasurement("Negative", -5);

            Assert.AreEqual(5           , fromTicks.DurationMilliseconds);
            Assert.AreEqual("Elapsed: 5", fromTicks.ToString()          );
            Assert.AreEqual(0           , negative.DurationMilliseconds );
        }

        /// <summary>
        /// Verifies that existing healthy hardware is reused exactly once.
        /// </summary>
        [TestMethod]
        public void ProviderReusesHealthyHardwareAndDisposesDuplicateDevices()
        {
            // Arrange
            var provider    = new TestDiagnosticProvider();
            var device      = new TestDevice("Device", true);
            var existing    = new TestHardware("Device", true);
            var hardware    = new List<TestHardware>();
            var hardwareIDs = new HashSet<string>(StringComparer.Ordinal);
            var existingByID = new Dictionary<string, TestHardware>(StringComparer.Ordinal)
            {
                [existing.ID] = existing,
            };

            // Act and assert
            Assert.IsTrue(provider.Reuse(hardware, hardwareIDs, existingByID, device));
            Assert.IsTrue(device.IsDisposed);

            CollectionAssert.AreEqual(new[] { existing }, hardware);

            var duplicateDevice = new TestDevice("Device", true);

            Assert.IsTrue(provider.Reuse(hardware, hardwareIDs, existingByID, duplicateDevice));
            Assert.IsTrue(duplicateDevice.IsDisposed);

            Assert.HasCount(1, hardware);

            Assert.IsFalse(provider.Reuse(hardware, hardwareIDs, existingByID, null));
            Assert.IsFalse(provider.Reuse(hardware, hardwareIDs, null, new TestDevice("Device", true)));
            Assert.IsFalse(provider.Reuse(hardware, hardwareIDs, existingByID, new TestDevice("Missing", true)));

            var failedHardware = new TestHardware("Failed", false);

            Assert.IsFalse(provider.Reuse(
                hardware,
                hardwareIDs,
                new Dictionary<string, TestHardware> { [failedHardware.ID] = failedHardware },
                new TestDevice("Failed", true)));
        }

        /// <summary>
        /// Verifies that the provider keeps devices it accepts and disposes devices it rejects.
        /// </summary>
        [TestMethod]
        public void ProviderAddsDevicesAndHandlesFailures()
        {
            // Arrange
            var provider    = new TestDiagnosticProvider();
            var hardware    = new List<TestHardware>();
            var hardwareIDs = new HashSet<string>(StringComparer.Ordinal);

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => provider.Add(null, hardwareIDs, null, _ => null, _ => { }));
            Assert.ThrowsExactly<ArgumentNullException>(() => provider.Add(hardware, null, null, _ => null, _ => { }));
            Assert.ThrowsExactly<ArgumentNullException>(() => provider.Add(hardware, hardwareIDs, null, null, _ => { }));
            Assert.ThrowsExactly<ArgumentNullException>(() => provider.Add(hardware, hardwareIDs, null, _ => null, null));

            Assert.IsFalse(provider.AddDefault(hardware, hardwareIDs, null));

            var successfulDevice = new TestDevice("Successful", true);

            Assert.IsTrue(provider.AddDefault(hardware, hardwareIDs, successfulDevice));

            Assert.IsFalse(successfulDevice.IsDisposed);

            Assert.HasCount(1, hardware);
            Assert.HasCount(2, provider.GetPerformanceMeasurements());

            var duplicateDevice = new TestDevice("Successful", true);

            Assert.IsFalse(provider.AddDefault(hardware, hardwareIDs, duplicateDevice));

            Assert.IsTrue(duplicateDevice.IsDisposed);

            var failedInitialization = new TestDevice("FailedInitialization", false);

            Assert.IsFalse(provider.AddDefault(hardware, hardwareIDs, failedInitialization));

            Assert.IsTrue(failedInitialization.IsDisposed);

            var failedFactory = new TestDevice("FailedFactory", true);

            Assert.IsFalse(provider.Add(
                hardware,
                hardwareIDs,
                failedFactory,
                _ => throw new InvalidOperationException(),
                _ => { }));

            Assert.IsTrue(failedFactory.IsDisposed);

            var failedRefresh = new TestDevice("FailedRefresh", true);

            Assert.IsFalse(provider.Add(
                hardware,
                hardwareIDs,
                failedRefresh,
                device => new TestHardware(device.ID, true),
                _ => throw new InvalidOperationException()));

            Assert.IsTrue(failedRefresh.IsDisposed);
        }

        /// <summary>
        /// Verifies that shared device discovery reports protocol misses and initialization failures.
        /// </summary>
        [TestMethod]
        public void ProviderDeviceLifecycleReportsDiagnosticReasons()
        {
            // Arrange
            var provider = new TestDiagnosticProvider();
            var logger = new Logger { IsEnabled = true, LogLevel = LogLevel.Debug };

            var hardware = new List<TestHardware>();
            var hardwareIDs = new HashSet<string>(StringComparer.Ordinal);

            // Act
            provider.Add(hardware, hardwareIDs, null, _ => null, _ => { }, logger);
            provider.Add(hardware, hardwareIDs, new TestDevice("Uninitialized", false), device => new TestHardware(device.ID, true), _ => { }, logger);
            provider.Add(hardware, hardwareIDs, new TestDevice("Healthy"      , true ), device => new TestHardware(device.ID, true), _ => { }, logger);
            provider.Add(hardware, hardwareIDs, new TestDevice("Healthy"      , true ), device => new TestHardware(device.ID, true), _ => { }, logger);
            provider.Add(hardware, hardwareIDs, new TestDevice("Throwing"     , true ), _ => throw new InvalidOperationException("Test initialization failure."), _ => { }, logger);

            var messages = logger.Select(item => item.Message).ToArray();

            // Assert
            Assert.IsTrue(messages.Any(message => message.Contains("did not match a supported device protocol", StringComparison.Ordinal)));
            Assert.IsTrue(messages.Any(message => message.Contains("did not initialize successfully", StringComparison.Ordinal)));
            Assert.IsTrue(messages.Any(message => message.Contains("was initialized", StringComparison.Ordinal)));
            Assert.IsTrue(messages.Any(message => message.Contains("discovered more than once", StringComparison.Ordinal)));
            Assert.IsTrue(messages.Any(message => message.Contains("initialization or initial refresh failed", StringComparison.Ordinal)));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Pairs a sensor identifier factory with its expected prefix.
        /// </summary>
        private readonly struct SensorIDFactory
        {
            #region Constructor

            /// <summary>
            /// Creates a value that pairs a sensor identifier factory with its expected prefix.
            /// </summary>
            /// <param name="prefix">The expected sensor prefix.</param>
            /// <param name="factory">The sensor identifier factory.</param>
            public SensorIDFactory(string prefix, Func<string, string> factory)
            {
                Prefix  = prefix;
                Factory = factory;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the expected sensor prefix.
            /// </summary>
            public string Prefix { get; }

            /// <summary>
            /// Gets the sensor identifier factory.
            /// </summary>
            public Func<string, string> Factory { get; }

            #endregion
        }

        /// <summary>
        /// Exposes the protected provider lifecycle helpers for deterministic unit tests.
        /// </summary>
        sealed class TestDiagnosticProvider : HardwarePerformanceDiagnosticProviderBase
        {
            #region Public

            /// <summary>
            /// Attempts to add a test device.
            /// </summary>
            public bool Add(
                ICollection<TestHardware> hardware,
                ISet<string> hardwareIDs,
                TestDevice device,
                Func<TestDevice, TestHardware> factory,
                Action<TestHardware> refresh,
                ILogger logger = null)
            {
                return TryAddHardwareDevice(hardware, hardwareIDs, device, "Test", factory, refresh, logger);
            }

            /// <summary>
            /// Attempts to add a test device using the ordinary successful delegates.
            /// </summary>
            public bool AddDefault(
                ICollection<TestHardware> hardware,
                ISet<string> hardwareIDs,
                TestDevice device)
            {
                return Add(
                    hardware,
                    hardwareIDs,
                    device,
                    value => new TestHardware(value.ID, true),
                    value => value.Refresh());
            }

            /// <summary>
            /// Attempts to reuse test hardware.
            /// </summary>
            public bool Reuse(
                ICollection<TestHardware> hardware,
                ISet<string> hardwareIDs,
                IReadOnlyDictionary<string, TestHardware> existingByID,
                TestDevice device)
            {
                return TryReuseExistingHardware(hardware, hardwareIDs, existingByID, device);
            }

            #endregion
        }

        /// <summary>
        /// Provides deterministic device lifecycle behavior.
        /// </summary>
        sealed class TestDevice : IHardwareDevice
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestDevice"/> class.
            /// </summary>
            public TestDevice(string id, bool initializeResult)
            {
                ID               = id;
                InitializeResult = initializeResult;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name => ID;

            /// <inheritdoc/>
            public string Manufacturer => string.Empty;

            /// <inheritdoc/>
            public string Model => string.Empty;

            /// <inheritdoc/>
            public string SerialNumber => string.Empty;

            /// <inheritdoc/>
            public string HardwareVersion => string.Empty;

            /// <inheritdoc/>
            public string FirmwareVersion => string.Empty;

            /// <inheritdoc/>
            public HardwareType HardwareType => HardwareType.Other;

            /// <inheritdoc/>
            public IReadOnlyList<ISensor> Sensors => Array.Empty<ISensor>();

            /// <summary>
            /// Gets a value indicating whether the device has been disposed.
            /// </summary>
            public bool IsDisposed { get; private set; }

            /// <summary>
            /// Gets the deterministic initialization result.
            /// </summary>
            public bool InitializeResult { get; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool Initialize() => InitializeResult;

            /// <inheritdoc/>
            public bool Refresh() => true;

            /// <inheritdoc/>
            public void Dispose()
            {
                IsDisposed = true;
            }

            #endregion
        }

        /// <summary>
        /// Provides a minimal hardware model with controllable refresh health.
        /// </summary>
        sealed class TestHardware : IHardware, IHardwareRefreshStatus
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestHardware"/> class.
            /// </summary>
            public TestHardware(string id, bool lastRefreshSucceeded)
            {
                ID                   = id;
                LastRefreshSucceeded = lastRefreshSucceeded;
            }

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name => ID;

            /// <inheritdoc/>
            public HardwareType HardwareType => HardwareType.Other;

            /// <inheritdoc/>
            public string Manufacturer => string.Empty;

            /// <inheritdoc/>
            public string Model => string.Empty;

            /// <inheritdoc/>
            public string SerialNumber => string.Empty;

            /// <inheritdoc/>
            public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

            /// <inheritdoc/>
            public IReadOnlyList<ISensor> Sensors => Array.Empty<ISensor>();

            /// <inheritdoc/>
            public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

            /// <inheritdoc/>
            public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

            /// <inheritdoc/>
            public bool LastRefreshSucceeded { get; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Refresh()
            {
            }

            #endregion
        }

        #endregion
    }
}
