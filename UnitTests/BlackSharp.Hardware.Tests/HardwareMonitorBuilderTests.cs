// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Chipset.Provider;
using BlackSharp.Hardware.Enums;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Internal;
using BlackSharp.Hardware.Memory.Provider;
using BlackSharp.Hardware.Reporting;
using BlackSharp.Hardware.SMBIOS.Provider;
using BlackSharp.Hardware.Tests.Reporting;

namespace BlackSharp.Hardware.Tests
{
    /// <summary>
    /// Verifies every hardware monitor builder registration and configuration entry point.
    /// </summary>
    [TestClass]
    public sealed class HardwareMonitorBuilderTests
    {
        #region Public

        /// <summary>
        /// Verifies preservation of an assembly-owned logger across monitor lifetime.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void MonitorKeepsStandaloneAssemblyLogger()
        {
            // Arrange
            var assemblyLogger = HardwareAssemblyLog<MemoryHardwareProvider>.Logger;

            // Act
            using (var monitor = new HardwareMonitorBuilder()
                .WithProvider("Empty", new EmptyProviderFactory())
                .WithRediscoveryInterval(TimeSpan.Zero)
                .Open())
            {
                // Assert
                Assert.AreSame(assemblyLogger, HardwareAssemblyLog<MemoryHardwareProvider>.Logger);
            }

            // Assert
            Assert.AreSame(assemblyLogger, HardwareAssemblyLog<MemoryHardwareProvider>.Logger);
        }

        /// <summary>
        /// Verifies independent file-backed provider loggers with minimal logging settings.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void StandaloneProviderOptionsRouteDiagnosticsToAssemblyFiles()
        {
            // Arrange
            var chipsetPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");
            var smbiosPath  = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

            try
            {
                // Act
                _ = new ChipsetHardwareProvider(new ChipsetHardwareProviderOptions
                {
                    LogFilePath = chipsetPath,
                });

                _ = new SMBIOSHardwareProvider(new SMBIOSHardwareProviderOptions
                {
                    LogFilePath = smbiosPath,
                });

                HardwareAssemblyLog<ChipsetHardwareProvider>.Error("Chipset diagnostic");
                HardwareAssemblyLog<SMBIOSHardwareProvider >.Error("SMBIOS diagnostic");

                // Assert
                Assert.AreEqual(chipsetPath  , HardwareAssemblyLog<ChipsetHardwareProvider>.Logger.FilePath);
                Assert.AreEqual(smbiosPath   , HardwareAssemblyLog<SMBIOSHardwareProvider >.Logger.FilePath);

                StringAssert.Contains(File.ReadAllText(chipsetPath  ), "Chipset diagnostic");
                StringAssert.Contains(File.ReadAllText(smbiosPath   ), "SMBIOS diagnostic");
            }
            finally
            {
                HardwareAssemblyLog<ChipsetHardwareProvider>.ConfigureFilePath(null);
                HardwareAssemblyLog<SMBIOSHardwareProvider >.ConfigureFilePath(null);

                File.Delete(chipsetPath);
                File.Delete(smbiosPath);
            }
        }

        /// <summary>
        /// Verifies that provider lifecycle messages use the assembly-owned file and respect live severity changes.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void ProviderLifecycleDiagnosticsUseAssemblyLogger()
        {
            // Arrange
            var assemblyName = typeof(EmptyProvider).Assembly.GetName().Name;
            var previousLevel = HardwareAssemblyLogging.GetLogger(assemblyName).LogLevel;
            var logFilePath   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

            try
            {
                HardwareAssemblyLogging.ConfigureFilePath(assemblyName, logFilePath);
                HardwareAssemblyLogging.SetLogLevel(LogLevel.Debug);

                // Act
                using (var monitor = new HardwareMonitorBuilder()
                    .WithProvider("Empty", new EmptyProviderFactory())
                    .WithRediscoveryInterval(TimeSpan.Zero)
                    .Open())
                {
                }

                var messages = File.ReadAllText(logFilePath);

                HardwareAssemblyLogging.SetLogLevel(LogLevel.Error);
                var previousLength = new FileInfo(logFilePath).Length;

                using (var filteredMonitor = new HardwareMonitorBuilder()
                    .WithProvider("Empty", new EmptyProviderFactory())
                    .WithRediscoveryInterval(TimeSpan.Zero)
                    .Open())
                {
                }

                // Assert
                StringAssert.Contains(messages, "Provider initialized");
                StringAssert.Contains(messages, "Discovery completed");

                Assert.AreEqual(previousLength, new FileInfo(logFilePath).Length);
            }
            finally
            {
                HardwareAssemblyLogging.ConfigureFilePath(assemblyName, null);
                HardwareAssemblyLogging.SetLogLevel(previousLevel);

                File.Delete(logFilePath);
            }
        }

        /// <summary>
        /// Verifies that a failed custom provider factory logs to its declared assembly.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void FailedCustomProviderUsesRegisteredAssemblyLogger()
        {
            // Arrange
            var assemblyName = typeof(EmptyProvider).Assembly.GetName().Name;
            var logFilePath   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

            try
            {
                HardwareAssemblyLogging.ConfigureFilePath(assemblyName, logFilePath);

                // Act
                using var monitor = new HardwareMonitorBuilder()
                    .WithProvider<EmptyProvider>("UnrelatedName", new FailingProviderFactory())
                    .WithProvider("Healthy", new EmptyProviderFactory())
                    .WithRediscoveryInterval(TimeSpan.Zero)
                    .Open();

                // Assert
                StringAssert.Contains(File.ReadAllText(logFilePath), "Provider initialization failed.");
            }
            finally
            {
                HardwareAssemblyLogging.ConfigureFilePath(assemblyName, null);

                File.Delete(logFilePath);
            }
        }

        /// <summary>
        /// Verifies that all built-in registrations are fluent and retain configured options until opening.
        /// </summary>
        [TestMethod]
        public void BuiltInRegistrationsSupportDefaultAndConfiguredOverloads()
        {
            // Arrange
            var builder = new HardwareMonitorBuilder();

            // Act and assert
            Assert.AreSame(builder, builder.WithACPI());
            Assert.AreSame(builder, builder.WithACPI(_ => { }));
            Assert.AreSame(builder, builder.WithAuxiliaryControllers());
            Assert.AreSame(builder, builder.WithAuxiliaryControllers(_ => { }));
            Assert.AreSame(builder, builder.WithBattery());
            Assert.AreSame(builder, builder.WithChipset());
            Assert.AreSame(builder, builder.WithChipset(_ => { }));
            Assert.AreSame(builder, builder.WithCooler());
            Assert.AreSame(builder, builder.WithCooler(_ => { }));
            Assert.AreSame(builder, builder.WithCPU());
            Assert.AreSame(builder, builder.WithCPU(_ => { }));
            Assert.AreSame(builder, builder.WithEmbeddedController());
            Assert.AreSame(builder, builder.WithEmbeddedController(_ => { }));
            Assert.AreSame(builder, builder.WithDisplay());
            Assert.AreSame(builder, builder.WithDisplay(_ => { }));
            Assert.AreSame(builder, builder.WithGPU());
            Assert.AreSame(builder, builder.WithGPU(_ => { }));
            Assert.AreSame(builder, builder.WithMainboard());
            Assert.AreSame(builder, builder.WithMainboard(_ => { }));
            Assert.AreSame(builder, builder.WithMemory());

            Assert.AreSame(builder, builder.WithMemory(options =>
            {
                options.IncludeSystemMemoryHardware     = false;
                options.IncludeMemoryModules            = false;
                options.IncludeMemoryControllerHardware = false;
            }));

            Assert.AreSame(builder, builder.WithNetwork());
            Assert.AreSame(builder, builder.WithNetwork(_ => { }));
            Assert.AreSame(builder, builder.WithPowerMonitor());
            Assert.AreSame(builder, builder.WithPowerMonitor(_ => { }));
            Assert.AreSame(builder, builder.WithPSU());
            Assert.AreSame(builder, builder.WithPSU(_ => { }));
            Assert.AreSame(builder, builder.WithSMBIOS());
            Assert.AreSame(builder, builder.WithSMBIOS(_ => { }));
            Assert.AreSame(builder, builder.WithStorage());
            Assert.AreSame(builder, builder.WithStorage(_ => { }));
            Assert.AreSame(builder, builder.WithSuperIO());
            Assert.AreSame(builder, builder.WithSuperIO(_ => { }));
            Assert.AreSame(builder, builder.WithRediscoveryInterval(TimeSpan.FromSeconds(1)));
            Assert.AreSame(builder, builder.WithDriverOptions(_ => { }));
            Assert.AreSame(builder, builder.WithSensorLifecycle(_ => { }));
            Assert.AreSame(builder, builder.WithProvider("Empty", new EmptyProviderFactory()));

            Assert.ThrowsExactly<ArgumentNullException>(() => builder.WithDriverOptions(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => builder.WithSensorLifecycle(null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => builder.WithRediscoveryInterval(TimeSpan.FromMilliseconds(-1)));
        }

        /// <summary>
        /// Verifies both asynchronous open overloads with a simulated provider.
        /// </summary>
        [TestMethod]
        public async Task OpenAsync_OverloadsCreateUsableMonitor()
        {
            // Arrange
            using var first = await new HardwareMonitorBuilder()
                .WithProvider("Empty", new EmptyProviderFactory())
                .OpenAsync();

            // Act
            using var second = await new HardwareMonitorBuilder()
                .WithProvider("Empty", new EmptyProviderFactory())
                .OpenAsync(CancellationToken.None);

            // Assert
            Assert.AreEqual(0, first.Hardware.Count );
            Assert.AreEqual(0, second.Hardware.Count);
        }

        /// <summary>
        /// Verifies refresh, reporting, fan-control validation and disposed-state guards with an empty provider.
        /// </summary>
        [TestMethod]
        public async Task EmptyMonitorSupportsCompleteLifecycleAndDisposedGuards()
        {
            // Arrange
            var reportOptions = new HardwareReportOptions { IncludeSMBIOSData = false };

            var monitor = new HardwareMonitorBuilder()
                .WithProvider("Empty", new EmptyProviderFactory())
                .WithRediscoveryInterval(TimeSpan.Zero)
                .Open();

            // Assert
            Assert.AreEqual(TimeSpan.Zero, monitor.RediscoveryInterval);
            Assert.AreEqual(0            , monitor.Hardware.Count     );

            Assert.IsNull(monitor.LastRefreshDurationMilliseconds);
            Assert.IsNull(monitor.LastReportBuildDurationMilliseconds);

            monitor.RediscoveryInterval = TimeSpan.FromMilliseconds(100);
            monitor.RediscoveryInterval = TimeSpan.Zero;

            // Act and assert
            Assert.IsNotNull(monitor.GetReport(reportOptions));
            Assert.IsNotNull(await monitor.GetReportAsync(reportOptions));
            Assert.IsNotNull(await monitor.RefreshAndGetReportAsync(reportOptions, CancellationToken.None));

            monitor.Refresh();
            await monitor.RefreshAsync();
            await monitor.RefreshAsync(CancellationToken.None);
            monitor.Rediscover();
            await monitor.RediscoverAsync();
            await monitor.RediscoverAsync(CancellationToken.None);

            Assert.IsTrue(monitor.LastRefreshDurationMilliseconds.HasValue);
            Assert.IsTrue(monitor.LastReportBuildDurationMilliseconds.HasValue);

            var hardware = new MinimalHardware();

            Assert.ThrowsExactly<ArgumentNullException>(() => monitor.TrySetAutomaticFanControl(null, null));

            await Assert.ThrowsExactlyAsync<ArgumentNullException>(() =>
                monitor.TrySetAutomaticFanControlAsync(null, null, CancellationToken.None));

            Assert.ThrowsExactly<ArgumentNullException>(() => monitor.TrySetManualFanDutyPercent(null, null, 50));

            await Assert.ThrowsExactlyAsync<ArgumentNullException>(() =>
                monitor.TrySetManualFanDutyPercentAsync(null, null, 50, CancellationToken.None));

            Assert.IsFalse(monitor.TrySetAutomaticFanControl(hardware, null));
            Assert.IsFalse(await monitor.TrySetAutomaticFanControlAsync(hardware, null, CancellationToken.None));
            Assert.IsFalse(monitor.TrySetManualFanDutyPercent(hardware, null, 50));
            Assert.IsFalse(await monitor.TrySetManualFanDutyPercentAsync(hardware, null, 50, CancellationToken.None));

            monitor.Dispose();
            monitor.Dispose();

            Assert.ThrowsExactly<ObjectDisposedException>(() => _ = monitor.Hardware);
            Assert.ThrowsExactly<ObjectDisposedException>(() => _ = monitor.LastRefreshDurationMilliseconds);
            Assert.ThrowsExactly<ObjectDisposedException>(() => _ = monitor.LastReportBuildDurationMilliseconds);
            Assert.ThrowsExactly<ObjectDisposedException>(() => monitor.RediscoveryInterval = TimeSpan.Zero);
            Assert.ThrowsExactly<ObjectDisposedException>(() => monitor.GetReport(reportOptions));
            Assert.ThrowsExactly<ObjectDisposedException>(() => monitor.Refresh());
            Assert.ThrowsExactly<ObjectDisposedException>(() => monitor.Rediscover());
            Assert.ThrowsExactly<ObjectDisposedException>(() => monitor.TrySetAutomaticFanControl(hardware, null));
            Assert.ThrowsExactly<ObjectDisposedException>(() => monitor.TrySetManualFanDutyPercent(hardware, null, 50));

            await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => monitor.GetReportAsync(reportOptions));
            await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => monitor.RefreshAndGetReportAsync(reportOptions));
            await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => monitor.RefreshAsync());
            await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => monitor.RediscoverAsync());
            await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
                monitor.TrySetAutomaticFanControlAsync(hardware, null, CancellationToken.None));
            await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
                monitor.TrySetManualFanDutyPercentAsync(hardware, null, 50, CancellationToken.None));
        }

        /// <summary>
        /// Verifies provider registration validation, factory selection and driver requirements.
        /// </summary>
        [TestMethod]
        public void ProviderRegistrationsValidateFactoriesAndSelectTheAvailablePath()
        {
            // Arrange
            var factory = new EmptyProviderFactory();

            // Act
            var ordinary = HardwareMonitorProviderRegistration.Create("Ordinary", ProviderDriverMode.None    , factory);
            var required = HardwareMonitorProviderRegistration.Create("Required", ProviderDriverMode.Required, factory);
            var optional = HardwareMonitorProviderRegistration.Create("Optional", ProviderDriverMode.Optional, factory);

            var first    = ordinary.CreateProvider(null);
            var second   = ordinary.CreateProvider(null);
            var fallback = optional.CreateProvider(null);

            // Assert
            Assert.IsInstanceOfType<EmptyProvider>(first);
            Assert.AreNotSame(first, second);
            Assert.IsInstanceOfType<EmptyProvider>(fallback);

            Assert.IsFalse(ordinary.RequiresDriver);
            Assert.IsTrue(required.RequiresDriver);
            Assert.IsFalse(optional.RequiresDriver);

            Assert.ThrowsExactly<ArgumentNullException>(() => required.CreateProvider(null));

            Assert.AreEqual(typeof(EmptyProvider).Assembly.GetName().Name, ordinary.AssemblyName);
            Assert.AreEqual(typeof(EmptyProvider), ordinary.ProviderType);

            Assert.ThrowsExactly<ArgumentNullException      >(() => HardwareMonitorProviderRegistration.Create<EmptyProvider>("Provider", ProviderDriverMode.None, null));
            Assert.ThrowsExactly<ArgumentException          >(() => HardwareMonitorProviderRegistration.Create<IHardwareProvider>("Provider", ProviderDriverMode.None, factory));
            Assert.ThrowsExactly<ArgumentException          >(() => HardwareMonitorProviderRegistration.Create(" ", ProviderDriverMode.None, factory));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => HardwareMonitorProviderRegistration.Create("Provider", (ProviderDriverMode)99, factory));
        }

        /// <summary>
        /// Verifies that only driver-aware factories receive the available device.
        /// </summary>
        [TestMethod]
        public void ProviderRegistrationPassesDriverOnlyToDriverAwareFactories()
        {
            // Arrange
            using var backend = new HardwareReportCoverageTests.FailingNativeHardwareBackend();
            using var device  = new DriverDevice(backend);

            var factory  = new EmptyProviderFactory();
            var ordinary = HardwareMonitorProviderRegistration.Create("Ordinary", ProviderDriverMode.None    , factory);
            var optional = HardwareMonitorProviderRegistration.Create("Optional", ProviderDriverMode.Optional, factory);
            var required = HardwareMonitorProviderRegistration.Create("Required", ProviderDriverMode.Required, factory);

            // Act
            var independent = ordinary.CreateProvider(device);
            var fallback    = optional.CreateProvider(null);
            var enhanced    = optional.CreateProvider(device);
            var dependent   = required.CreateProvider(device);

            // Assert
            Assert.IsNull(((EmptyProvider)independent).Driver);
            Assert.IsNull(((EmptyProvider)fallback).Driver);

            Assert.AreSame(device, ((EmptyProvider)enhanced).Driver);
            Assert.AreSame(device, ((EmptyProvider)dependent).Driver);

            Assert.AreEqual(0, backend.ControlCallCount);
        }

        /// <summary>
        /// Verifies discovery validation, periodic rediscovery and disposal of invalid or duplicate hardware.
        /// </summary>
        [TestMethod]
        public void ProviderDiscoveryFiltersInvalidAndDuplicateHardware()
        {
            // Arrange
            var first      = new MinimalHardware("duplicate");
            var duplicate  = new MinimalHardware("duplicate");
            var missingID  = new MinimalHardware(string.Empty);
            var provider   = new PeriodicProvider(new IHardware[] { null, missingID, first, duplicate });

            using var monitor = new HardwareMonitorBuilder()
                .WithProvider("Periodic", provider)
                .WithRediscoveryInterval(TimeSpan.Zero)
                .Open();

            // Act and assert
            Assert.AreEqual(1, monitor.Hardware.Count);
            Assert.AreSame(first, monitor.Hardware.Single());

            monitor.Rediscover();

            Assert.AreEqual(1, provider.DiscoverCount  );
            Assert.AreEqual(1, provider.RediscoverCount);

            Assert.IsTrue(missingID.IsDisposed);
            Assert.IsTrue(duplicate.IsDisposed);
            Assert.AreEqual(1, monitor.Hardware.Count);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Creates a fresh empty provider for each initialization.
        /// </summary>
        private sealed class EmptyProviderFactory : IHardwareProviderFactory<EmptyProvider>
        {
            #region Public

            /// <inheritdoc/>
            public EmptyProvider CreateProvider(DriverDevice driver)
            {
                return new EmptyProvider { Driver = driver };
            }

            #endregion
        }

        /// <summary>
        /// Simulates an error during provider construction.
        /// </summary>
        private sealed class FailingProviderFactory : IHardwareProviderFactory<EmptyProvider>
        {
            #region Public

            /// <inheritdoc/>
            public EmptyProvider CreateProvider(DriverDevice driver)
            {
                throw new InvalidOperationException("Factory failed.");
            }

            #endregion
        }

        /// <summary>
        /// Provides an empty provider for builder orchestration tests.
        /// </summary>
        sealed class EmptyProvider : IHardwareProvider
        {
            #region Properties

            /// <summary>
            /// Gets or sets the driver passed to the factory.
            /// </summary>
            public DriverDevice Driver { get; set; }

            #endregion

            #region Public

            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                return Array.Empty<IHardware>();
            }

            #endregion
        }

        /// <summary>
        /// Provides hardware with sensor monitoring for the builder test.
        /// </summary>
        class MinimalHardware : IHardware, IDisposable
        {
            #region Constructor

            public MinimalHardware(string id = "minimal", HardwareType hardwareType = HardwareType.Other)
            {
                ID           = id;
                HardwareType = hardwareType;
            }

            #endregion

            #region Properties

            public string ID { get; }

            public string Name => "Minimal";

            public HardwareType HardwareType { get; }

            public string Manufacturer => string.Empty;

            public string Model => string.Empty;

            public string SerialNumber => string.Empty;

            public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

            public IReadOnlyList<ISensor> Sensors => Array.Empty<ISensor>();

            public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

            public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

            public int RefreshCount { get; private set; }

            public bool ThrowOnRefresh { get; set; }

            public bool ThrowOnDispose { get; set; }

            public bool IsDisposed { get; private set; }

            #endregion

            #region Public

            public void Refresh()
            {
                ++RefreshCount;

                if (ThrowOnRefresh)
                {
                    throw new IOException("Refresh failed.");
                }
            }

            public void Dispose()
            {
                IsDisposed = true;

                if (ThrowOnDispose)
                {
                    throw new IOException("Dispose failed.");
                }
            }

            #endregion
        }

        /// <summary>
        /// Provides distinct initial and periodic discovery entry points.
        /// </summary>
        sealed class PeriodicProvider : IHardwareProvider, IPeriodicHardwareRediscoveryProvider,
            IHardwareProviderFactory<PeriodicProvider>
        {
            #region Constructor

            public PeriodicProvider(IReadOnlyList<IHardware> hardware)
            {
                _hardware = hardware;
            }

            #endregion

            #region Fields

            readonly IReadOnlyList<IHardware> _hardware;

            #endregion

            #region Properties

            public int DiscoverCount { get; private set; }

            public int RediscoverCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public PeriodicProvider CreateProvider(DriverDevice driver)
            {
                return this;
            }

            public IReadOnlyList<IHardware> DiscoverHardware()
            {
                ++DiscoverCount;

                return _hardware;
            }

            public IReadOnlyList<IHardware> RediscoverHardware()
            {
                ++RediscoverCount;

                return _hardware;
            }

            #endregion
        }

        #endregion
    }
}
