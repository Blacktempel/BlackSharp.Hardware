// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Provider.Linux;
using BlackSharp.Hardware.SuperIO.Provider.SMBus;
using BlackSharp.Hardware.SuperIO.Reader;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.SuperIO.Provider.SuperIOHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides super I/O hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class SuperIOHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public SuperIOHardwareProvider(DriverDevice device)
            : this(
                new DriverMainboardChipAccess(device),
                new SuperIOHardwareProviderOptions(),
                new SMBusSuperIOHardwareProvider(device))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public SuperIOHardwareProvider(SuperIOHardwareProviderOptions options)
            : this(null, options, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public SuperIOHardwareProvider(DriverDevice device, SuperIOHardwareProviderOptions options)
            : this(
                new DriverMainboardChipAccess(device),
                options,
                new SMBusSuperIOHardwareProvider(device, options?.SensorLifecycleOptions))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public SuperIOHardwareProvider(IMainboardChipAccess access)
            : this(access, new SuperIOHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public SuperIOHardwareProvider(IMainboardChipAccess access, SuperIOHardwareProviderOptions options)
            : this(access, options, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="smbusSuperIOHardwareProvider">
        /// The SMBus super I/O hardware provider used by the operation.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        internal SuperIOHardwareProvider(
            IMainboardChipAccess access,
            SuperIOHardwareProviderOptions options,
            SMBusSuperIOHardwareProvider smbusSuperIOHardwareProvider)
        {
            _access                       = access;
            _options                      = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);
            _smbusSuperIOHardwareProvider = smbusSuperIOHardwareProvider;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMainboardChipAccess           _access;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly SuperIOHardwareProviderOptions _options;

        /// <summary>
        /// Stores the SMBus super I/O hardware provider state associated with this instance.
        /// </summary>
        private readonly SMBusSuperIOHardwareProvider   _smbusSuperIOHardwareProvider;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return DiscoverDriverHardware(true);
            }
            else if (PlatformOperatingSystem.IsLinux())
            {
                return DiscoverLinuxHardware();
            }
            else
            {
                return Array.Empty<IHardware>();
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Discovers Linux hardware.
        /// </summary>
        /// <returns>The discover Linux hardware entries.</returns>
        internal IReadOnlyList<IHardware> DiscoverLinuxHardware()
        {
            return DiscoverLinuxHardware(GetLinuxHwmonPath(_options));
        }

        /// <summary>
        /// Discovers Linux hardware.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <returns>The discover Linux hardware entries.</returns>
        internal IReadOnlyList<IHardware> DiscoverLinuxHardware(string hwmonPath)
        {
            var result = new List<IHardware>();

            try
            {
                result.AddRange(DiscoverDriverHardware(false));
            }
            catch (Exception ex)
            {
                // Linux hwmon and SMBus SuperIO discovery may still succeed without direct chip access.
                HardwareLog.Log(LogLevel.Warn, "Direct mainboard chip discovery failed; Linux hwmon and SMBus discovery will continue.", ex);
            }

            try
            {
                result.AddRange(new LinuxHwmonHardwareProvider(
                        hwmonPath,
                        _options.SensorLifecycleOptions,
                        _options.EnableFanControlWrites)
                    .DiscoverHardware()
                    .Where(hardware =>
                        hardware?.HardwareType == HardwareType.Other)
                    .ToArray());
            }
            catch (Exception ex)
            {
                // SMBus-based SuperIO discovery may still succeed without hwmon.
                HardwareLog.Log(LogLevel.Warn, $"Linux hwmon discovery failed at '{hwmonPath}'; SMBus discovery will continue.", ex);
            }

            AddSMBusHardware(result);

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Discovers driver hardware.
        /// </summary>
        /// <param name="includeSMBus">The include SMBus used by the operation.</param>
        /// <returns>The discover driver hardware entries.</returns>
        private IReadOnlyList<IHardware> DiscoverDriverHardware(bool includeSMBus)
        {
            if (_access == null)
            {
                HardwareLog.Debug("Direct mainboard chip discovery is unavailable because no chip access was configured.");
                return Array.Empty<IHardware>();
            }

            var readerOptions = new SuperIOReaderOptions
            {
                IncludeHiddenSensors = _options.IncludeHiddenSensors,
            };

            var fanControlOptions = new SuperIOFanControlOptions
            {
                EnableFanControlWrites              = _options.EnableFanControlWrites,
                EnableFanCurveWrites                = _options.EnableFanCurveWrites,
                EnableFanControlConfigurationWrites = _options.EnableFanControlConfigurationWrites,
            };

            var reader = new SuperIOReader(_access, readerOptions);

            var fanControlBackend = new SuperIOFanControlBackend(_access, fanControlOptions);

            var result = new List<IHardware>();

            // Create hardware for every driver-discovered chip supported by the selected reader path.
            if (!_access.TryGetMainboardChips(out var chips, out _))
            {
                return result;
            }

            foreach (var chip in chips)
            {
                if (!reader.Supports(chip))
                {
                    HardwareLog.Debug($"Mainboard chip '{chip.Identity.ChipName}' is not supported by the selected SuperIO reader.");
                    continue;
                }

                try
                {
                    result.Add(new SuperIOHardware(chip, reader, fanControlBackend, _options.SensorLifecycleOptions));
                }
                catch (Exception ex)
                {
                    // Skip only the chip that could not be initialized.
                    HardwareLog.Log(LogLevel.Warn, $"Mainboard chip '{chip.Identity.ChipName}' could not be initialized.", ex);
                }
            }

            if (includeSMBus)
            {
                AddSMBusHardware(result);
            }

            return result;
        }

        /// <summary>
        /// Retrieves Linux hwmon path.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested Linux hwmon path.</returns>
        private static string GetLinuxHwmonPath(SuperIOHardwareProviderOptions options)
        {
            return options.LinuxHwmonPath;
        }

        /// <summary>
        /// Adds SMBus hardware.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        private void AddSMBusHardware(List<IHardware> result)
        {
            if (_smbusSuperIOHardwareProvider == null)
            {
                return;
            }

            try
            {
                foreach (var hardware in _smbusSuperIOHardwareProvider.DiscoverHardware())
                {
                    if (hardware != null)
                    {
                        result.Add(hardware);
                    }
                }
            }
            catch (Exception ex)
            {
                // SMBus-based SuperIO discovery must not hide LPC SuperIO chips.
                HardwareLog.Log(LogLevel.Warn, "SMBus SuperIO discovery failed; direct SuperIO chips remain available.", ex);
            }
        }

        #endregion
    }
}
