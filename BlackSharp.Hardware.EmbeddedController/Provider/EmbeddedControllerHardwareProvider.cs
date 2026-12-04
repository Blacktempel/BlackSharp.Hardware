// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.FanControl;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Provider.Linux;
using BlackSharp.Hardware.SuperIO.Reader;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Provider.EmbeddedControllerHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Provides embedded controller hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class EmbeddedControllerHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public EmbeddedControllerHardwareProvider(DriverDevice device)
            : this(new DriverMainboardChipAccess(device), new EmbeddedControllerHardwareProviderOptions())
        {
            _chromeOsEcAccess ??= new DriverChromeOsEcAccess(device);
            _ipmiProvider       = CreateIPMIProvider(device);
            _lenovoLegionAccess = _lenovoLegionAccess ?? DriverLenovoLegionEcAccess.GetShared(device);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public EmbeddedControllerHardwareProvider(EmbeddedControllerHardwareProviderOptions options)
            : this((IMainboardChipAccess)null, options)
        {
            if (PlatformOperatingSystem.IsLinux())
            {
                _chromeOsEcAccess ??= new DriverChromeOsEcAccess();
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public EmbeddedControllerHardwareProvider(DriverDevice device, EmbeddedControllerHardwareProviderOptions options)
            : this(new DriverMainboardChipAccess(device), options)
        {
            _chromeOsEcAccess ??= new DriverChromeOsEcAccess(device);
            _ipmiProvider       = CreateIPMIProvider(device);
            _lenovoLegionAccess = _lenovoLegionAccess ?? DriverLenovoLegionEcAccess.GetShared(device);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public EmbeddedControllerHardwareProvider(IMainboardChipAccess access)
            : this(access, new EmbeddedControllerHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        public EmbeddedControllerHardwareProvider(
            IMainboardChipAccess access,
            EmbeddedControllerHardwareProviderOptions options)
        {
            _access             = access;
            _options            = (options ?? throw new ArgumentNullException(nameof(options))).Clone();
            _chromeOsEcAccess   = _options.ChromeOsEcAccess;
            _lenovoLegionAccess = _options.LenovoLegionAccess;

            HardwareLog.ConfigureFilePath(_options.LogFilePath);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMainboardChipAccess                      _access;

        /// <summary>
        /// Stores the optional platform ChromeOS EC transport.
        /// </summary>
        private readonly IChromeOsEcAccess                         _chromeOsEcAccess;

        /// <summary>
        /// Stores the validated Legion EC transport for the hardware's control session.
        /// </summary>
        private readonly ILenovoLegionEcAccess                     _lenovoLegionAccess;

        /// <summary>
        /// Stores the optional IPMI provider.
        /// </summary>
        private readonly IPMIHardwareProvider                      _ipmiProvider;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly EmbeddedControllerHardwareProviderOptions _options;

        #endregion

        #region Public

        /// <summary>
        /// Discovers the Legion EC through the configured transport.
        /// </summary>
        /// <param name="mainboard">Optional hardware metadata; null resolves the platform's mainboard identity.</param>
        /// <returns>The Legion hardware, or null when the transport is unavailable or rejects the query.</returns>
        public IHardware DiscoverLenovoLegionHardware(MainboardIdentity mainboard = null)
        {
            if (_lenovoLegionAccess == null)
            {
                return null;
            }

            try
            {
                if (!_lenovoLegionAccess.TryReadState(Guid.Empty, out var state) || state == null)
                {
                    HardwareLog.Debug("Lenovo Legion EC discovery found no validated controller.");

                    return null;
                }

                var identity = mainboard ?? ResolveMainboardIdentity();

                return new LenovoLegionEcHardware(
                    _lenovoLegionAccess,
                    identity,
                    _options.SensorLifecycleOptions,
                    _options.EnableFanControlWrites,
                    state);
            }
            catch (Exception ex)
            {
                HardwareLog.Log(LogLevel.Warn, "Lenovo Legion EC discovery failed.", ex);

                return null;
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            IReadOnlyList<IHardware> hardware;

            // Linux can also discover the EC through cros_ec or hwmon when the BlackSharp driver is unavailable.
            if (PlatformOperatingSystem.IsWindows())
            {
                hardware = DiscoverDriverHardware();
            }
            else if (PlatformOperatingSystem.IsLinux())
            {
                hardware = DiscoverLinuxHardware();
            }
            else
            {
                HardwareLog.Debug("Embedded-controller discovery skipped on an unsupported operating system.");

                return Array.Empty<IHardware>();
            }

            var result = hardware.ToList();
            var legion = DiscoverLenovoLegionHardware();

            if (legion != null)
            {
                result.Add(legion);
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
        /// Discovers Linux hardware.
        /// </summary>
        /// <returns>The discover Linux hardware entries.</returns>
        internal IReadOnlyList<IHardware> DiscoverLinuxHardware()
        {
            var result = new List<IHardware>();

            try
            {
                if (_access != null)
                {
                    result.AddRange(DiscoverDriverHardware());
                }
            }
            catch (Exception ex)
            {
                // ChromeOS EC discovery can still use the Linux system device when BlackSharp access fails.
                HardwareLog.Log(LogLevel.Warn, "Direct embedded-controller discovery failed; Linux device and hwmon discovery will continue.", ex);
            }

            if (_chromeOsEcAccess != null && !result.OfType<ChromeOsEcHardware>().Any())
            {
                try
                {
                    var mainboard = ResolveMainboardIdentity();
                    var hardware  = DiscoverChromeOsEcHardware(mainboard);

                    if (hardware != null)
                    {
                        result.Add(hardware);
                    }
                }
                catch (Exception ex)
                {
                    // hwmon may still provide the sensors when SMBIOS or the cros_ec device is unavailable.
                    HardwareLog.Log(LogLevel.Warn, "ChromeOS EC discovery through the character device failed; hwmon discovery will continue.", ex);
                }
            }

            if (!result.OfType<ChromeOsEcHardware>().Any())
            {
                result.AddRange(DiscoverChromeOsEcHwmonHardware());
            }

            return result;
        }

        /// <summary>
        /// Restricts LPC probing to the Framework board family supported by the reference implementation.
        /// </summary>
        /// <param name="mainboard">The SMBIOS mainboard identity.</param>
        /// <returns><see langword="true"/> for a Framework board.</returns>
        internal static bool IsFrameworkMainboard(MainboardIdentity mainboard)
        {
            return mainboard != null
                && ((mainboard.Manufacturer?.StartsWith("Framework", StringComparison.OrdinalIgnoreCase) ?? false)
                 || (mainboard.ProductName?.StartsWith("FRAN", StringComparison.OrdinalIgnoreCase) ?? false)
                 || (mainboard.ProductName?.StartsWith("FRAP", StringComparison.OrdinalIgnoreCase) ?? false));
        }

        #endregion

        #region Private

        /// <summary>
        /// Gets the board identity supplied for embedded-controller discovery.
        /// </summary>
        /// <returns>The configured or platform board identity; an unavailable source yields an empty identity.</returns>
        private MainboardIdentity ResolveMainboardIdentity()
        {
            var provider = _options.MainboardIdentityProvider ?? SuperIOReader.CreateDefaultMainboardIdentityProvider();

            return provider.GetMainboardIdentityOrEmpty();
        }

        /// <summary>
        /// Shares lifecycle settings and this assembly's log destination with BMC discovery.
        /// </summary>
        /// <param name="device">The caller-owned native device.</param>
        /// <returns>The independent IPMI provider.</returns>
        private IPMIHardwareProvider CreateIPMIProvider(DriverDevice device)
        {
            return new IPMIHardwareProvider(device, new IPMIHardwareProviderOptions
            {
                SensorLifecycleOptions = _options.SensorLifecycleOptions,
                LogFilePath            = _options.LogFilePath,
            });
        }

        /// <summary>
        /// Discovers driver hardware.
        /// </summary>
        /// <returns>The discover driver hardware entries.</returns>
        private IReadOnlyList<IHardware> DiscoverDriverHardware()
        {
            if (_access == null)
            {
                HardwareLog.Debug("Direct embedded-controller discovery is unavailable because no chip access was configured.");

                return Array.Empty<IHardware>();
            }

            var readerOptions = new EmbeddedControllerReaderOptions
            {
                IncludeHiddenSensors      = _options.IncludeHiddenSensors,
                MainboardIdentityProvider = _options.MainboardIdentityProvider,
            };

            var fanControlOptions = new EmbeddedControllerFanControlOptions
            {
                MainboardIdentityProvider           = _options.MainboardIdentityProvider,
                EnableFanControlWrites              = _options.EnableFanControlWrites,
                EnableFanCurveWrites                = _options.EnableFanCurveWrites,
                EnableFanControlConfigurationWrites = _options.EnableFanControlConfigurationWrites,
            };

            var superIOFanControlOptions = new SuperIOFanControlOptions
            {
                MainboardIdentityProvider           = _options.MainboardIdentityProvider,
                EnableFanControlWrites              = _options.EnableFanControlWrites,
                EnableFanCurveWrites                = _options.EnableFanCurveWrites,
                EnableFanControlConfigurationWrites = _options.EnableFanControlConfigurationWrites,
            };

            var reader                   = new EmbeddedControllerReader(_access, readerOptions);
            var fanControlBackend        = new EmbeddedControllerFanControlBackend(_access, fanControlOptions);

            var superIOReader            = _options.IncludeSuperIOFanControlFallback
                ? new SuperIOReader(_access, new SuperIOReaderOptions { MainboardIdentityProvider = _options.MainboardIdentityProvider })
                : null;
            var superIOFanControlBackend = _options.IncludeSuperIOFanControlFallback ? new SuperIOFanControlBackend(_access, superIOFanControlOptions) : null;

            var result = new List<IHardware>();

            // Retrieve the mainboard chip inventory from the access backend.
            if (!_access.TryGetMainboardChips(out var chips, out _))
            {
                return result;
            }

            foreach (var chip in chips)
            {
                if (!reader.Supports(chip))
                {
                    HardwareLog.Debug($"Mainboard chip '{chip.Identity.ChipName}' is not supported by the embedded-controller reader.");
                    continue;
                }

                try
                {
                    result.Add(
                        new EmbeddedControllerHardware(
                            chip,
                            reader,
                            fanControlBackend,
                            superIOReader != null && superIOReader.Supports(chip)
                                ? superIOFanControlBackend
                                : null,
                            _options.SensorLifecycleOptions));
                }
                catch (Exception ex)
                {
                    // Skip only the chip that could not be initialized.
                    HardwareLog.Log(LogLevel.Warn,
                        $"Embedded-controller chip '{chip.Identity.ChipName}' could not be initialized.", ex);
                }
            }

            // ChromeOS EC is a separate firmware interface, not a Super I/O chip.
            var chromeOsEcHardware = DiscoverChromeOsEcHardware(reader.Mainboard);

            if (chromeOsEcHardware != null)
            {
                result.Add(chromeOsEcHardware);
            }

            return result;
        }

        /// <summary>
        /// Probes the platform-specific ChromeOS EC transport directly.
        /// </summary>
        /// <param name="mainboard">The detected mainboard identity.</param>
        /// <returns>The EC hardware or <see langword="null"/> when no usable sensors were found.</returns>
        private IHardware DiscoverChromeOsEcHardware(MainboardIdentity mainboard)
        {
            // The Linux cros_ec device identifies the controller itself; only raw Windows LPC probing needs a board gate.
            if (_chromeOsEcAccess == null
             || (!PlatformOperatingSystem.IsLinux() && !IsFrameworkMainboard(mainboard)))
            {
                HardwareLog.Debug("ChromeOS EC probe skipped because the transport is unavailable or the Windows mainboard is not supported.");
                return null;
            }

            try
            {
                if (_chromeOsEcAccess.TryReadSensorMemoryMap(out var data))
                {
                    var hardware = new ChromeOsEcHardware(
                        _chromeOsEcAccess,
                        mainboard,
                        _options.SensorLifecycleOptions,
                        data);

                    if (hardware.Sensors.Count == 0)
                    {
                        HardwareLog.Debug("ChromeOS EC probe returned no usable sensors.");
                        return null;
                    }

                    HardwareLog.Debug($"ChromeOS EC probe returned {hardware.Sensors.Count} sensor(s).");
                    return hardware;
                }

                HardwareLog.Debug("ChromeOS EC sensor memory map could not be read.");
            }
            catch (Exception ex)
            {
                // Unsupported firmware or a failed probe must not suppress other EC hardware.
                HardwareLog.Log(LogLevel.Warn, "ChromeOS EC sensor probe failed; other embedded controllers remain available.", ex);
            }

            return null;
        }

        /// <summary>
        /// Uses the kernel cros_ec hwmon device when the character-device protocol is unavailable.
        /// </summary>
        /// <returns>The read-only ChromeOS EC hwmon hardware entries.</returns>
        private IReadOnlyList<IHardware> DiscoverChromeOsEcHwmonHardware()
        {
            try
            {
                return new LinuxHwmonHardwareProvider(
                        _options.LinuxHwmonPath,
                        _options.SensorLifecycleOptions,
                        false)
                    .DiscoverHardware()
                    .Where(hardware =>
                        hardware?.Model?.StartsWith("cros_ec", StringComparison.OrdinalIgnoreCase) == true
                        && hardware.Sensors.Count != 0)
                    .ToArray();
            }
            catch (Exception ex)
            {
                HardwareLog.Log(LogLevel.Warn, "ChromeOS EC hwmon discovery failed.", ex);
                return Array.Empty<IHardware>();
            }
        }

        #endregion
    }
}
