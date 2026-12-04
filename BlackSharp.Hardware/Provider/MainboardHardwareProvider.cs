// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.EmbeddedController.FanControl;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Provider.Linux;
using BlackSharp.Hardware.SuperIO.Provider.SMBus;
using BlackSharp.Hardware.SuperIO.Reader;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Provider
{
    /// <summary>
    /// Provides mainboard hardware services to the hardware monitoring pipeline.
    /// </summary>
    internal sealed class MainboardHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Configures driver-backed mainboard chips, embedded controllers and BMC sensor discovery.
        /// </summary>
        /// <param name="driver">The caller-owned native hardware device.</param>
        /// <param name="options">The enabled hardware categories, write policies and diagnostic paths.</param>
        public MainboardHardwareProvider(DriverDevice driver, MainboardHardwareProviderOptions options)
            : this(
                new DriverMainboardChipAccess(driver ?? throw new ArgumentNullException(nameof(driver))),
                new SMBusSuperIOHardwareProvider(driver, options?.SensorLifecycleOptions),
                options)
        {
            if (_options.IncludeEmbeddedController)
            {
                _embeddedControllerProvider = new EmbeddedControllerHardwareProvider(driver, new EmbeddedControllerHardwareProviderOptions
                {
                    EnableFanControlWrites = _options.EnableFanControlWrites,
                    SensorLifecycleOptions = _options.SensorLifecycleOptions,
                    LogFilePath            = _options.EmbeddedControllerLogFilePath,
                });

                _ipmiProvider = new IPMIHardwareProvider(driver, new IPMIHardwareProviderOptions
                {
                    SensorLifecycleOptions = _options.SensorLifecycleOptions,
                    LogFilePath            = _options.EmbeddedControllerLogFilePath,
                });
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MainboardHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        public MainboardHardwareProvider(MainboardHardwareProviderOptions options)
        {
            _options                    = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            ConfigureLogFiles();

            _linuxHwmonHardwareProvider = new LinuxHwmonHardwareProvider(
                GetLinuxHwmonPath(_options),
                _options.SensorLifecycleOptions,
                _options.EnableFanControlWrites);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MainboardHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public MainboardHardwareProvider(IMainboardChipAccess access, MainboardHardwareProviderOptions options)
            : this(access, null, options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MainboardHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="smbusSuperIOHardwareProvider">
        /// The SMBus super I/O hardware provider used by the operation.
        /// </param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        private MainboardHardwareProvider(
            IMainboardChipAccess access,
            SMBusSuperIOHardwareProvider smbusSuperIOHardwareProvider,
            MainboardHardwareProviderOptions options)
        {
            _access                       = access ?? throw new ArgumentNullException(nameof(access));
            _smbusSuperIOHardwareProvider = smbusSuperIOHardwareProvider;
            _options                      = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            ConfigureLogFiles();

            _linuxHwmonHardwareProvider   = new LinuxHwmonHardwareProvider(
                GetLinuxHwmonPath(_options),
                _options.SensorLifecycleOptions,
                _options.EnableFanControlWrites);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Supplies the detected mainboard chips and their byte-register access.
        /// </summary>
        private readonly IMainboardChipAccess                _access;

        /// <summary>
        /// Discovers validated Legion controllers through the caller-owned driver.
        /// </summary>
        private readonly EmbeddedControllerHardwareProvider _embeddedControllerProvider;

        /// <summary>
        /// Discovers BMC sensors.
        /// </summary>
        private readonly IPMIHardwareProvider                _ipmiProvider;

        /// <summary>
        /// Discovers sensors exposed by Linux hwmon entries.
        /// </summary>
        private readonly LinuxHwmonHardwareProvider          _linuxHwmonHardwareProvider;

        /// <summary>
        /// Stores the copied category filters, write policies and diagnostic paths.
        /// </summary>
        private readonly MainboardHardwareProviderOptions    _options;

        /// <summary>
        /// Discovers SuperIO devices accessible through SMBus, or null for register-only discovery.
        /// </summary>
        private readonly SMBusSuperIOHardwareProvider        _smbusSuperIOHardwareProvider;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            IReadOnlyList<IHardware> hardware;

            if (PlatformOperatingSystem.IsWindows())
            {
                hardware = DiscoverDriverHardware(true);
            }
            else if (PlatformOperatingSystem.IsLinux())
            {
                hardware = DiscoverLinuxHardware();
            }
            else
            {
                return Array.Empty<IHardware>();
            }

            if (_embeddedControllerProvider == null && _ipmiProvider == null)
            {
                return hardware;
            }

            var result = new List<IHardware>(hardware);

            // Legion EC access has a separate protocol from the enumerated mainboard chips.
            if (_embeddedControllerProvider != null)
            {
                var mainboard      = _options.MainboardIdentityProvider?.GetMainboardIdentityOrEmpty();
                var legionHardware = _embeddedControllerProvider.DiscoverLenovoLegionHardware(mainboard);

                if (legionHardware != null)
                {
                    result.Add(legionHardware);
                }
            }

            if (_ipmiProvider != null)
            {
                result.AddRange(_ipmiProvider.DiscoverHardware());
            }

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Combines driver-backed mainboard sensors with the configured Linux hwmon directory.
        /// </summary>
        /// <returns>The discovered mainboard hardware.</returns>
        internal IReadOnlyList<IHardware> DiscoverLinuxHardware()
        {
            return DiscoverLinuxHardware(_linuxHwmonHardwareProvider);
        }

        /// <summary>
        /// Combines driver-backed mainboard sensors with an explicit Linux hwmon directory.
        /// </summary>
        /// <param name="hwmonPath">The Linux hwmon class directory to enumerate.</param>
        /// <returns>The discovered mainboard hardware.</returns>
        internal IReadOnlyList<IHardware> DiscoverLinuxHardware(string hwmonPath)
        {
            return DiscoverLinuxHardware(
                new LinuxHwmonHardwareProvider(
                    hwmonPath,
                    _options.SensorLifecycleOptions,
                    _options.EnableFanControlWrites));
        }

        #endregion

        #region Private

        /// <summary>
        /// Routes mainboard and selected child-assembly diagnostics to their configured files.
        /// </summary>
        private void ConfigureLogFiles()
        {
            HardwareAssemblyLog<MainboardHardwareProvider>.ConfigureFilePath(_options.LogFilePath);

            if (_options.IncludeEmbeddedController && _options.EmbeddedControllerLogFilePath != null)
            {
                HardwareAssemblyLog<EmbeddedControllerReader>.ConfigureFilePath(_options.EmbeddedControllerLogFilePath);
            }

            if (_options.IncludeSuperIO && _options.SuperIOLogFilePath != null)
            {
                HardwareAssemblyLog<SuperIOReader>.ConfigureFilePath(_options.SuperIOLogFilePath);
            }
        }

        /// <summary>
        /// Collects direct-register, hwmon and SMBus mainboard hardware.
        /// </summary>
        /// <param name="linuxHwmonHardwareProvider">The hwmon directory enumerator.</param>
        /// <returns>The successfully discovered hardware from the enabled categories.</returns>
        private IReadOnlyList<IHardware> DiscoverLinuxHardware(LinuxHwmonHardwareProvider linuxHwmonHardwareProvider)
        {
            ClearPerformanceMeasurements();

            var result = new List<IHardware>();

            try
            {
                result.AddRange(DiscoverDriverHardware(false));
            }
            catch
            {
                // Linux hwmon and SMBus SuperIO discovery may still succeed without direct chip access.
            }

            try
            {
                var hardware = MeasurePerformance(
                    nameof(LinuxHwmonHardwareProvider.DiscoverHardware),
                    () => linuxHwmonHardwareProvider.DiscoverHardware());

                if (_options.IncludeOther)
                {
                    result.AddRange(hardware.Where(item => item?.HardwareType == HardwareType.Other));
                }
            }
            catch
            {
                // SMBus-based SuperIO discovery may still succeed without hwmon.
            }

            AddSMBusSuperIOHardware(result);

            return result;
        }

        /// <summary>
        /// Creates sensor readers and hardware objects for the driver's detected mainboard chips.
        /// </summary>
        /// <param name="includeSMBusSuperIO">Whether to append SMBus SuperIO devices.</param>
        /// <returns>The supported devices discovered through the supplied driver access.</returns>
        private IReadOnlyList<IHardware> DiscoverDriverHardware(bool includeSMBusSuperIO)
        {
            if (_access == null)
            {
                return Array.Empty<IHardware>();
            }

            ClearPerformanceMeasurements();

            // Readers discover sensor channels, while matching backends retain the write state needed for fan controls.
            SuperIOReader                       superIOReader                       = null;
            EmbeddedControllerReader            embeddedControllerReader            = null;
            SuperIOFanControlBackend            superIOFanControlBackend            = null;
            EmbeddedControllerFanControlBackend embeddedControllerFanControlBackend = null;

            MeasurePerformance(
                "CreateReadersAndBackends",
                () =>
                {
                    var superIOReaderOptions = new SuperIOReaderOptions
                    {
                        IncludeHiddenSensors      = _options.IncludeHiddenSensors,
                        MainboardIdentityProvider = _options.MainboardIdentityProvider,
                    };

                    var embeddedControllerReaderOptions = new EmbeddedControllerReaderOptions
                    {
                        IncludeHiddenSensors      = _options.IncludeHiddenSensors,
                        MainboardIdentityProvider = _options.MainboardIdentityProvider,
                    };

                    var superIOFanControlOptions = new SuperIOFanControlOptions
                    {
                        MainboardIdentityProvider           = _options.MainboardIdentityProvider,
                        EnableFanControlWrites              = _options.EnableFanControlWrites,
                        EnableFanCurveWrites                = _options.EnableFanCurveWrites,
                        EnableFanControlConfigurationWrites = _options.EnableFanControlConfigurationWrites,
                    };

                    var embeddedControllerFanControlOptions = new EmbeddedControllerFanControlOptions
                    {
                        MainboardIdentityProvider           = _options.MainboardIdentityProvider,
                        EnableFanControlWrites              = _options.EnableFanControlWrites,
                        EnableFanCurveWrites                = _options.EnableFanCurveWrites,
                        EnableFanControlConfigurationWrites = _options.EnableFanControlConfigurationWrites,
                    };

                    superIOReader = new SuperIOReader(_access, superIOReaderOptions);
                    embeddedControllerReader = new EmbeddedControllerReader(_access, embeddedControllerReaderOptions);

                    superIOFanControlBackend = new SuperIOFanControlBackend(_access, superIOFanControlOptions);
                    embeddedControllerFanControlBackend = new EmbeddedControllerFanControlBackend(_access, embeddedControllerFanControlOptions);
                });

            var result = new List<IHardware>();

            IReadOnlyList<MainboardChipDevice> chips = null;
            var succeeded = MeasurePerformance(
                nameof(IMainboardChipAccess.TryGetMainboardChips),
                () => _access.TryGetMainboardChips(out chips, out _));

            if (!succeeded)
            {
                return result;
            }

            // Build one mainboard child device for every detected chip supported by the active reader.
            foreach (var chip in chips)
            {
                var chipPrefix = "Chip " + chip.Index + " ";

                var supportsEmbeddedController = MeasurePerformance(
                    chipPrefix + "SupportsEmbeddedController",
                    () =>
                        _options.IncludeEmbeddedController
                     && embeddedControllerReader.Supports(chip));

                var supportsSuperIO = MeasurePerformance(
                    chipPrefix + "SupportsSuperIO",
                    () =>
                        _options.IncludeSuperIO
                     && superIOReader.Supports(chip));

                if (supportsEmbeddedController)
                {
                    TryAddHardware(
                        result,
                        () => MeasurePerformance(
                            chipPrefix + "CreateEmbeddedControllerHardware",
                            () => new EmbeddedControllerHardware(
                                chip,
                                embeddedControllerReader,
                                embeddedControllerFanControlBackend,
                                supportsSuperIO ? superIOFanControlBackend : null,
                                _options.SensorLifecycleOptions)));
                }
                else if (supportsSuperIO)
                {
                    TryAddHardware(
                        result,
                        () => MeasurePerformance(
                            chipPrefix + "CreateSuperIOHardware",
                            () => new SuperIOHardware(
                                chip,
                                superIOReader,
                                superIOFanControlBackend,
                                _options.SensorLifecycleOptions)));
                }
            }

            if (includeSMBusSuperIO)
            {
                AddSMBusSuperIOHardware(result);
            }

            return result;
        }

        /// <summary>
        /// Reads the configured Linux hwmon class directory.
        /// </summary>
        /// <param name="options">The mainboard discovery settings.</param>
        /// <returns>The configured Linux hwmon directory.</returns>
        private static string GetLinuxHwmonPath(MainboardHardwareProviderOptions options)
        {
            return options.LinuxHwmonPath;
        }

        /// <summary>
        /// Appends enabled SMBus SuperIO devices, ignoring failures in this optional source.
        /// </summary>
        /// <param name="result">The collection receiving discovered devices.</param>
        private void AddSMBusSuperIOHardware(List<IHardware> result)
        {
            if (!_options.IncludeSuperIO || _smbusSuperIOHardwareProvider == null)
            {
                return;
            }

            try
            {
                var hardware = MeasurePerformance(
                    nameof(SMBusSuperIOHardwareProvider.DiscoverHardware),
                    () => _smbusSuperIOHardwareProvider.DiscoverHardware());

                // Append each non-null device returned by SMBus discovery.
                foreach (var item in hardware)
                {
                    if (item != null)
                    {
                        result.Add(item);
                    }
                }
            }
            catch
            {
                // Optional SMBus SuperIO discovery must not hide LPC SuperIO or EC chips.
            }
        }

        /// <summary>
        /// Appends the device returned by a factory, ignoring null results and construction failures.
        /// </summary>
        /// <param name="result">The collection receiving the constructed device.</param>
        /// <param name="factory">The hardware constructor to invoke.</param>
        private static void TryAddHardware(List<IHardware> result, Func<IHardware> factory)
        {
            try
            {
                var hardware = factory();

                if (hardware != null)
                {
                    result.Add(hardware);
                }
            }
            catch
            {
                // One unavailable mainboard data path must not hide another supported path.
            }
        }

        #endregion
    }
}
