// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Configuration;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.ACPI.Provider;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Provider;
using BlackSharp.Hardware.Battery.Provider;
using BlackSharp.Hardware.Chipset.Provider;
using BlackSharp.Hardware.Constants;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.CPU.Provider;
using BlackSharp.Hardware.Display.Provider;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.GPU.Provider;
using BlackSharp.Hardware.Internal;
using BlackSharp.Hardware.Memory.Provider;
using BlackSharp.Hardware.Network.Provider;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.Hardware.Provider;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.Hardware.SMBIOS.Provider;
using BlackSharp.Hardware.Storage.Provider;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.UPS.Provider;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware
{
    /// <summary>
    /// Provides the hardware monitor builder implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class HardwareMonitorBuilder
    {
        #region Fields

        /// <summary>
        /// Stores the known registrations entries used by this component.
        /// </summary>
        private readonly List<HardwareMonitorProviderRegistration> _registrations                = new();

        /// <summary>
        /// Stores periodic rediscovery overrides by registered provider name.
        /// </summary>
        private readonly Dictionary<string, TimeSpan>              _providerRediscoveryIntervals = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores the known sensor lifecycle option setters entries used by this component.
        /// </summary>
        private readonly List<Action<SensorLifecycleOptions>>      _sensorLifecycleOptionSetters = new();

        /// <summary>
        /// Stores the driver options state associated with this instance.
        /// </summary>
        private DriverOptions          _driverOptions          = new();

        /// <summary>
        /// Stores the rediscovery interval state associated with this instance.
        /// </summary>
        private TimeSpan               _rediscoveryInterval    = HardwareMonitor.DefaultRediscoveryInterval;

        /// <summary>
        /// Stores the sensor lifecycle options state associated with this instance.
        /// </summary>
        private SensorLifecycleOptions _sensorLifecycleOptions = new();

        #endregion

        #region Public

        /// <summary>
        /// Processes open for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by open.</returns>
        public HardwareMonitor Open()
        {
            HardwareMonitor monitor = null;

            try
            {
                monitor = new HardwareMonitor(
                    _registrations.ToArray(), CloneDriverOptions(_driverOptions), _rediscoveryInterval,
                    new Dictionary<string, TimeSpan>(_providerRediscoveryIntervals, StringComparer.OrdinalIgnoreCase));

                monitor.Open();

                return monitor;
            }
            catch
            {
                monitor?.Dispose();

                throw;
            }
        }

        /// <summary>
        /// Opens async.
        /// </summary>
        /// <returns>The value produced by open async.</returns>
        public Task<HardwareMonitor> OpenAsync()
        {
            return OpenAsync(CancellationToken.None);
        }

        /// <summary>
        /// Opens async.
        /// </summary>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>The value produced by open async.</returns>
        public Task<HardwareMonitor> OpenAsync(CancellationToken cancellationToken)
        {
            return Task.Run(Open, cancellationToken);
        }

        /// <summary>
        /// Adds ACPI thermal-zone discovery.
        /// </summary>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithACPI()
        {
            return WithACPI(null);
        }

        /// <summary>
        /// Adds ACPI thermal-zone discovery.
        /// </summary>
        /// <param name="configure">Optional provider configuration.</param>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithACPI(Action<ACPIHardwareProviderOptions> configure)
        {
            var options = new ACPIHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverOptional(
                    HardwareMonitorProviderNames.ACPI,
                    typeof(ACPIHardwareProvider),
                    () => new ACPIHardwareProvider(options),
                    driver => new ACPIHardwareProvider(driver, options),
                    HardwareType.ACPI));

            return this;
        }

        /// <summary>
        /// Processes with auxiliary controllers for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with auxiliary controllers.</returns>
        public HardwareMonitorBuilder WithAuxiliaryControllers()
        {
            return WithAuxiliaryControllers(null);
        }

        /// <summary>
        /// Adds auxiliary-controller discovery with provider-specific settings.
        /// </summary>
        /// <param name="configure">Configures sensor lifecycle and the diagnostic file path.</param>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithAuxiliaryControllers(Action<Nuc126HardwareProviderOptions> configure)
        {
            var options = new Nuc126HardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.AuxiliaryControllers,
                    typeof(Nuc126HardwareProvider),
                    () => new Nuc126HardwareProvider(options),
                    HardwareType.AuxiliaryController));

            return this;
        }

        /// <summary>
        /// Processes with battery for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with battery.</returns>
        public HardwareMonitorBuilder WithBattery()
        {
            return WithBattery(null);
        }

        /// <summary>
        /// Adds battery discovery with custom provider settings.
        /// </summary>
        /// <param name="configure">Configures battery discovery and its diagnostic file path.</param>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithBattery(Action<BatteryHardwareProviderOptions> configure)
        {
            var options = new BatteryHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.Battery,
                    typeof(BatteryHardwareProvider),
                    () => new BatteryHardwareProvider(options),
                    HardwareType.Battery));

            return this;
        }

        /// <summary>
        /// Adds independent Intel PCH thermal telemetry when the platform exposes it.
        /// </summary>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithChipset()
        {
            return WithChipset(null);
        }

        /// <summary>
        /// Adds chipset discovery with provider-specific settings.
        /// </summary>
        /// <param name="configure">Configures the diagnostic file path.</param>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithChipset(Action<ChipsetHardwareProviderOptions> configure)
        {
            var options = new ChipsetHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverOptional(
                    HardwareMonitorProviderNames.Chipset,
                    typeof(ChipsetHardwareProvider),
                    () => new ChipsetHardwareProvider(options),
                    driver => new ChipsetHardwareProvider(driver, options),
                    HardwareType.Chipset));

            return this;
        }

        /// <summary>
        /// Processes with cooler for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with cooler.</returns>
        public HardwareMonitorBuilder WithCooler()
        {
            return WithCooler(null);
        }

        /// <summary>
        /// Processes with cooler for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with cooler.</returns>
        public HardwareMonitorBuilder WithCooler(Action<CoolerHardwareProviderOptions> configure)
        {
            var options = new CoolerHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.Cooler,
                    typeof(CoolerHardwareProvider),
                    () => new CoolerHardwareProvider(options),
                    HardwareType.Cooling));

            return this;
        }

        /// <summary>
        /// Processes with CPU for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with CPU.</returns>
        public HardwareMonitorBuilder WithCPU()
        {
            return WithCPU(null);
        }

        /// <summary>
        /// Processes with CPU for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with CPU.</returns>
        public HardwareMonitorBuilder WithCPU(Action<CPUHardwareProviderOptions> configure)
        {
            var options = new CPUHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverBacked(
                    HardwareMonitorProviderNames.CPU,
                    typeof(CPUHardwareProvider),
                    driver => new CPUHardwareProvider(driver, options),
                    HardwareType.CPU));

            return this;
        }

        /// <summary>
        /// Processes with driver options for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with driver options.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="configure"/> is <see langword="null"/>.
        /// </exception>
        public HardwareMonitorBuilder WithDriverOptions(Action<DriverOptions> configure)
        {
            if (configure == null)
            {
                throw new ArgumentNullException(nameof(configure));
            }

            configure(_driverOptions);

            return this;
        }

        /// <summary>
        /// Processes with embedded controller for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with embedded controller.</returns>
        public HardwareMonitorBuilder WithEmbeddedController()
        {
            return WithEmbeddedController(null);
        }

        /// <summary>
        /// Processes with embedded controller for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with embedded controller.</returns>
        public HardwareMonitorBuilder WithEmbeddedController(Action<EmbeddedControllerHardwareProviderOptions> configure)
        {
            var options = new EmbeddedControllerHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverOptional(
                    HardwareMonitorProviderNames.EmbeddedController,
                    typeof(EmbeddedControllerHardwareProvider),
                    () => new EmbeddedControllerHardwareProvider(options),
                    driver => new EmbeddedControllerHardwareProvider(driver, options),
                    HardwareType.EmbeddedController));

            return this;
        }

        /// <summary>
        /// Processes with display for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with display.</returns>
        public HardwareMonitorBuilder WithDisplay()
        {
            return WithDisplay(null);
        }

        /// <summary>
        /// Processes with display for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with display.</returns>
        public HardwareMonitorBuilder WithDisplay(Action<DisplayHardwareProviderOptions> configure)
        {
            var options = new DisplayHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.Display,
                    typeof(DisplayHardwareProvider),
                    () => new DisplayHardwareProvider(options),
                    HardwareType.Display));

            return this;
        }

        /// <summary>
        /// Processes with GPU for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with GPU.</returns>
        public HardwareMonitorBuilder WithGPU()
        {
            return WithGPU(null);
        }

        /// <summary>
        /// Processes with GPU for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with GPU.</returns>
        public HardwareMonitorBuilder WithGPU(Action<GPUHardwareProviderOptions> configure)
        {
            var options = new GPUHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverOptional(
                    HardwareMonitorProviderNames.GPU,
                    typeof(GPUHardwareProvider),
                    () => new GPUHardwareProvider(options),
                    driver => new GPUHardwareProvider(driver, options),
                    HardwareType.GPU));

            return this;
        }

        /// <summary>
        /// Processes with mainboard for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with mainboard.</returns>
        public HardwareMonitorBuilder WithMainboard()
        {
            return WithMainboard(null);
        }

        /// <summary>
        /// Processes with mainboard for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with mainboard.</returns>
        public HardwareMonitorBuilder WithMainboard(Action<MainboardHardwareProviderOptions> configure)
        {
            var options = new MainboardHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverOptional(
                    HardwareMonitorProviderNames.Mainboard,
                    typeof(MainboardHardwareProvider),
                    () => new MainboardHardwareProvider(options),
                    driver => new MainboardHardwareProvider(driver, options),
                    HardwareType.EmbeddedController, HardwareType.SuperIO, HardwareType.Other));

            return this;
        }

        /// <summary>
        /// Processes with memory for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with memory.</returns>
        public HardwareMonitorBuilder WithMemory()
        {
            return WithMemory(null);
        }

        /// <summary>
        /// Processes with provider for the hardware monitor builder component.
        /// </summary>
        /// <typeparam name="TProvider">The concrete provider type that owns initialization diagnostics.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="providerFactory">The provider factory used by the operation.</param>
        /// <returns>The value produced by with provider.</returns>
        public HardwareMonitorBuilder WithProvider<TProvider>(string name, Func<TProvider> providerFactory)
            where TProvider : class, IHardwareProvider
        {
            _registrations.Add(HardwareMonitorProviderRegistration.Create(name, typeof(TProvider), providerFactory));

            return this;
        }

        /// <summary>
        /// Processes with memory for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with memory.</returns>
        public HardwareMonitorBuilder WithMemory(Action<MemoryHardwareProviderOptions> configure)
        {
            // Each provider receives its own lifecycle-options copy so later builder configuration cannot mutate a
            // provider that has already been registered.
            var options = new MemoryHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            // System memory comes from operating-system counters and does not require the native driver, whereas SPD
            // module discovery is registered separately as driver-backed hardware below.
            if (options.IncludeSystemMemoryHardware)
            {
                _registrations.Add(
                    HardwareMonitorProviderRegistration.Create(
                        HardwareMonitorProviderNames.SystemMemory,
                        typeof(SystemMemoryHardwareProvider),
                        () => new SystemMemoryHardwareProvider(CloneSensorLifecycleOptions(options.SensorLifecycleOptions)),
                        HardwareType.Memory));
            }

            if (options.IncludeMemoryModules)
            {
                _registrations.Add(
                    HardwareMonitorProviderRegistration.CreateDriverBacked(
                        HardwareMonitorProviderNames.Memory,
                        typeof(MemoryHardwareProvider),
                        driver => new MemoryHardwareProvider(driver, options),
                        HardwareType.Memory));

                _registrations.Add(
                    HardwareMonitorProviderRegistration.CreateDriverBacked(
                        HardwareMonitorProviderNames.MemoryBmcSpd,
                        typeof(H13SRABmcSpdProvider),
                        driver => new H13SRABmcSpdProvider(driver, options),
                        HardwareType.Memory));
            }

            if (options.IncludeMemoryControllerHardware)
            {
                _registrations.Add(
                    HardwareMonitorProviderRegistration.CreateDriverBacked(
                        HardwareMonitorProviderNames.MemoryController,
                        typeof(MemoryControllerHardwareProvider),
                        driver => new MemoryControllerHardwareProvider(
                            driver,
                            CloneSensorLifecycleOptions(options.SensorLifecycleOptions)),
                        HardwareType.Memory));
            }

            return this;
        }

        /// <summary>
        /// Processes with network for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with network.</returns>
        public HardwareMonitorBuilder WithNetwork()
        {
            return WithNetwork(null);
        }

        /// <summary>
        /// Processes with network for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with network.</returns>
        public HardwareMonitorBuilder WithNetwork(Action<NetworkHardwareProviderOptions> configure)
        {
            var options = new NetworkHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.Network,
                    typeof(NetworkHardwareProvider),
                    () => new NetworkHardwareProvider(options),
                    HardwareType.Network));

            if (PlatformOperatingSystem.IsWindows())
            {
                _registrations.Add(
                    HardwareMonitorProviderRegistration.CreateDriverBacked(
                        HardwareMonitorProviderNames.NetworkThermal,
                        typeof(AquantiaThermalHardwareProvider),
                        driver => new AquantiaThermalHardwareProvider(driver),
                        HardwareType.Network));
            }

            return this;
        }

        /// <summary>
        /// Processes with power monitor for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with power monitor.</returns>
        public HardwareMonitorBuilder WithPowerMonitor()
        {
            return WithPowerMonitor(null);
        }

        /// <summary>
        /// Processes with power monitor for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with power monitor.</returns>
        public HardwareMonitorBuilder WithPowerMonitor(Action<PowerMonitorHardwareProviderOptions> configure)
        {
            var options = new PowerMonitorHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.PowerMonitor,
                    typeof(PowerMonitorHardwareProvider),
                    () => new PowerMonitorHardwareProvider(options),
                    HardwareType.PowerMonitor));

            return this;
        }

        /// <summary>
        /// Processes with PSU for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with PSU.</returns>
        public HardwareMonitorBuilder WithPSU()
        {
            return WithPSU(null);
        }

        /// <summary>
        /// Processes with PSU for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with PSU.</returns>
        public HardwareMonitorBuilder WithPSU(Action<PSUHardwareProviderOptions> configure)
        {
            var options = new PSUHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.PSU,
                    typeof(PSUHardwareProvider),
                    () => new PSUHardwareProvider(options),
                    HardwareType.PSU));

            return this;
        }

        /// <summary>
        /// Processes with SMBIOS for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with SMBIOS.</returns>
        public HardwareMonitorBuilder WithSMBIOS()
        {
            return WithSMBIOS(null);
        }

        /// <summary>
        /// Adds SMBIOS discovery with provider-specific settings.
        /// </summary>
        /// <param name="configure">Configures the diagnostic file path.</param>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithSMBIOS(Action<SMBIOSHardwareProviderOptions> configure)
        {
            var options = new SMBIOSHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.SMBIOS,
                    typeof(SMBIOSHardwareProvider),
                    () => new SMBIOSHardwareProvider(options),
                    HardwareType.Firmware));

            return this;
        }

        /// <summary>
        /// Processes with storage for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with storage.</returns>
        public HardwareMonitorBuilder WithStorage()
        {
            return WithStorage(null);
        }

        /// <summary>
        /// Processes with storage for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with storage.</returns>
        public HardwareMonitorBuilder WithStorage(Action<StorageHardwareProviderOptions> configure)
        {
            var options = new StorageHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverOptional(
                    HardwareMonitorProviderNames.Storage,
                    typeof(StorageHardwareProvider),
                    () => new StorageHardwareProvider(options),
                    driver => new StorageHardwareProvider(driver, options),
                    HardwareType.Storage));

            return this;
        }

        /// <summary>
        /// Processes with sensor lifecycle for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with sensor lifecycle.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="configure"/> is <see langword="null"/>.
        /// </exception>
        public HardwareMonitorBuilder WithSensorLifecycle(Action<SensorLifecycleOptions> configure)
        {
            if (configure == null)
            {
                throw new ArgumentNullException(nameof(configure));
            }

            var options = CloneSensorLifecycleOptions(_sensorLifecycleOptions);

            configure(options);

            _sensorLifecycleOptions = options;

            foreach (var setOptions in _sensorLifecycleOptionSetters)
            {
                setOptions(options);
            }

            return this;
        }

        /// <summary>
        /// Overrides periodic rediscovery for the named provider.
        /// </summary>
        /// <param name="providerName">The registered provider name.</param>
        /// <param name="interval">The override, zero to disable periodic scans, or <see langword="null"/> to inherit the monitor interval.</param>
        /// <returns>This builder.</returns>
        /// <exception cref="ArgumentException">The provider name is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The interval is outside the supported range.</exception>
        /// <remarks>Explicit and provider-requested discovery ignore this override.</remarks>
        public HardwareMonitorBuilder WithProviderRediscoveryInterval(string providerName, TimeSpan? interval)
        {
            if (string.IsNullOrWhiteSpace(providerName))
            {
                throw new ArgumentException("The provider name must not be empty.", nameof(providerName));
            }

            if (interval is { } overrideInterval)
            {
                HardwareMonitor.ValidateRediscoveryInterval(overrideInterval);
                _providerRediscoveryIntervals[providerName] = overrideInterval;
            }
            else
            {
                _providerRediscoveryIntervals.Remove(providerName);
            }

            return this;
        }

        /// <summary>
        /// Processes with rediscovery interval for the hardware monitor builder component.
        /// </summary>
        /// <param name="interval">The interval used by the operation.</param>
        /// <returns>The value produced by with rediscovery interval.</returns>
        public HardwareMonitorBuilder WithRediscoveryInterval(TimeSpan interval)
        {
            HardwareMonitor.ValidateRediscoveryInterval(interval);

            _rediscoveryInterval = interval;

            return this;
        }

        /// <summary>
        /// Processes with super I/O for the hardware monitor builder component.
        /// </summary>
        /// <returns>The value produced by with super I/O.</returns>
        public HardwareMonitorBuilder WithSuperIO()
        {
            return WithSuperIO(null);
        }

        /// <summary>
        /// Processes with super I/O for the hardware monitor builder component.
        /// </summary>
        /// <param name="configure">The configure used by the operation.</param>
        /// <returns>The value produced by with super I/O.</returns>
        public HardwareMonitorBuilder WithSuperIO(Action<SuperIOHardwareProviderOptions> configure)
        {
            var options = new SuperIOHardwareProviderOptions
            {
                SensorLifecycleOptions = CloneSensorLifecycleOptions(_sensorLifecycleOptions),
            };

            TrackSensorLifecycleOptions(value => options.SensorLifecycleOptions = value);

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.CreateDriverOptional(
                    HardwareMonitorProviderNames.SuperIO,
                    typeof(SuperIOHardwareProvider),
                    () => new SuperIOHardwareProvider(options),
                    driver => new SuperIOHardwareProvider(driver, options),
                    HardwareType.SuperIO));

            return this;
        }

        /// <summary>
        /// Adds read-only discovery of UPS devices exposed by a NUT server.
        /// </summary>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithUPS()
        {
            return WithUPS(null);
        }

        /// <summary>
        /// Adds read-only discovery of UPS devices exposed by a NUT server.
        /// </summary>
        /// <param name="configure">Optional NUT endpoint configuration.</param>
        /// <returns>This builder.</returns>
        public HardwareMonitorBuilder WithUPS(Action<UPSHardwareProviderOptions> configure)
        {
            var options = new UPSHardwareProviderOptions();

            configure?.Invoke(options);

            _registrations.Add(
                HardwareMonitorProviderRegistration.Create(
                    HardwareMonitorProviderNames.UPS,
                    typeof(UPSHardwareProvider),
                    () => new UPSHardwareProvider(options),
                    HardwareType.UPS));

            return this;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes clone driver options for the hardware monitor builder component.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by clone driver options.</returns>
        private static DriverOptions CloneDriverOptions(DriverOptions options)
        {
            return new DriverOptions
            {
                //ServiceName                    = options.ServiceName,
                //DisplayName                    = options.DisplayName,
                //DevicePath                     = options.DevicePath,
                //DriverFileName                 = options.DriverFileName,
                //DriverResourceFileName         = options.DriverResourceFileName,
                LogFilePath                    = options.LogFilePath,
                StopServiceOnDispose           = options.StopServiceOnDispose,
                DeleteExtractedDriverOnDispose = options.DeleteExtractedDriverOnDispose,
                DeleteServiceOnDispose         = options.DeleteServiceOnDispose,
                ExpectedDriverHash             = options.ExpectedDriverHash,

                // Linux options
                //LinuxLibraryFileName                 = options.LinuxLibraryFileName,
                //LinuxLibraryResourceFileName         = options.LinuxLibraryResourceFileName,
                DeleteExtractedLinuxLibraryOnDispose = options.DeleteExtractedLinuxLibraryOnDispose,
                ExpectedLinuxLibraryHash             = options.ExpectedLinuxLibraryHash,
            };
        }

        /// <summary>
        /// Processes clone sensor lifecycle options for the hardware monitor builder component.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by clone sensor lifecycle options.</returns>
        private static SensorLifecycleOptions CloneSensorLifecycleOptions(SensorLifecycleOptions options)
        {
            return options?.Clone() ?? new SensorLifecycleOptions();
        }

        /// <summary>
        /// Processes track sensor lifecycle options for the hardware monitor builder component.
        /// </summary>
        /// <param name="setOptions">The set options used by the operation.</param>
        private void TrackSensorLifecycleOptions(Action<SensorLifecycleOptions> setOptions)
        {
            setOptions(CloneSensorLifecycleOptions(_sensorLifecycleOptions));

            _sensorLifecycleOptionSetters.Add(options => setOptions(CloneSensorLifecycleOptions(options)));
        }

        #endregion
    }
}
