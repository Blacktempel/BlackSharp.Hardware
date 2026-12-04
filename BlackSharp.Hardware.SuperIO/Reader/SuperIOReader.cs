// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Provider;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.SuperIO.Provider.SuperIOHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.SuperIO.Reader
{
    /// <summary>
    /// Reads super I/O data from the underlying device or platform.
    /// </summary>
    public sealed class SuperIOReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="providers">The providers used by the operation.</param>
        public SuperIOReader(IMainboardChipAccess access, IEnumerable<ISuperIOSensorProvider> providers)
            : this(access, providers, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="providers">The providers used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public SuperIOReader(IMainboardChipAccess access, IEnumerable<ISuperIOSensorProvider> providers, SuperIOReaderOptions options)
            : this(access, options, providers ?? throw new ArgumentNullException(nameof(providers)))
        {
        }

        /// <summary>
        /// Resolves the mainboard identity for a Super I/O reader.
        /// </summary>
        /// <param name="access">The register access for the reader.</param>
        /// <param name="options">The reader options. Null selects the default options.</param>
        /// <param name="providers">The sensor providers. Null selects the default providers for the mainboard.</param>
        private SuperIOReader(IMainboardChipAccess access, SuperIOReaderOptions options, IEnumerable<ISuperIOSensorProvider> providers)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));

            _options                             = options ?? new SuperIOReaderOptions();
            _options.Mainboard                 ??= MainboardIdentity.Empty;
            _options.MainboardIdentityProvider ??= CreateDefaultMainboardIdentityProvider();
            _options.BoardProfiles             ??= CreateDefaultBoardProfiles();

            if (_options.Mainboard.IsEmpty)
            {
                _options.Mainboard = _options.MainboardIdentityProvider.GetMainboardIdentityOrEmpty();
            }

            _providers = providers?.ToArray() ?? CreateDefaultProviders(_options.Mainboard);

            HardwareLog.Debug($"{nameof(SuperIOReader)} initialized: providers={_providers.Count}, profiles={_options.BoardProfiles.Count}, mainboard='{_options.Mainboard.Manufacturer} {_options.Mainboard.ProductName}'.");
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public SuperIOReader(IMainboardChipAccess access)
            : this(access, (SuperIOReaderOptions)null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public SuperIOReader(IMainboardChipAccess access, SuperIOReaderOptions options)
            : this(access, options, null)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMainboardChipAccess                            _access;

        /// <summary>
        /// Stores the known providers entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<ISuperIOSensorProvider>           _providers;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly SuperIOReaderOptions                            _options;

        /// <summary>
        /// Protects cached profile selections when multiple chips are refreshed concurrently.
        /// </summary>
        private readonly object                                          _boardProfileSyncRoot = new();

        /// <summary>
        /// Retains the selected profile for each detected chip index until its selection context changes.
        /// </summary>
        private readonly Dictionary<uint, SuperIOBoardProfileCacheEntry> _boardProfilesByChipIndex = new();

        #endregion

        #region Public

        /// <summary>
        /// Gets the detected mainboard identity used for board-specific sensor mapping.
        /// </summary>
        public MainboardIdentity Mainboard => _options.Mainboard;

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MainboardSensorReading> ReadSensors()
        {
            var readings = new List<MainboardSensorReading>();

            if (!_access.TryGetMainboardChips(out var chips, out _))
            {
                return readings;
            }

            HardwareLog.Debug($"SuperIO sensor read started for {chips.Count} chip(s).");

            foreach (var chip in chips)
            {
                var chipReadings = ReadSensors(chip);

                readings.AddRange(chipReadings);
            }

            HardwareLog.Info($"SuperIO sensor read finished: chips={chips.Count}, readings={readings.Count}.");

            return readings;
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(MainboardChipDevice chip)
        {
            chip = NormalizeBoardSpecificChip(chip);

            var  readings              = new List<MainboardSensorReading>();
            bool hasBoardAwareReadings = false;

            HardwareLog.Debug($"Reading SuperIO sensors for chip #{chip.Index}: vendor={chip.Identity.VendorName}({chip.Identity.Vendor}), chip={chip.Identity.ChipName}({chip.Identity.Chip}).");

            // Prefer the first board-aware provider and use generic readers only to fill sensor groups it did not supply.
            foreach (var provider in _providers)
            {
                if (!provider.Supports(chip))
                {
                    continue;
                }

                var providerName = provider.GetType().Name;

                HardwareLog.Debug($"SuperIO sensor provider '{providerName}' supports chip #{chip.Index}.");

                if (provider is ISuperIOReaderOptionsAwareSensorProvider optionsAwareProvider)
                {
                    var providerReadings = optionsAwareProvider.ReadSensors(_access, _options.Mainboard, chip, _options);

                    hasBoardAwareReadings |= providerReadings.Count > 0;

                    readings.AddRange(providerReadings);

                    LogProviderReadings(providerName, chip, providerReadings);
                }
                else if (provider is ISuperIOBoardAwareSensorProvider boardAwareProvider)
                {
                    var providerReadings = boardAwareProvider.ReadSensors(_access, _options.Mainboard, chip);

                    hasBoardAwareReadings |= providerReadings.Count > 0;

                    readings.AddRange(providerReadings);

                    LogProviderReadings(providerName, chip, providerReadings);
                }
                else
                {
                    var providerReadings = provider.ReadSensors(_access, chip);

                    readings.AddRange(providerReadings);

                    LogProviderReadings(providerName, chip, providerReadings);
                }
            }

            if (readings.Count == 0 || hasBoardAwareReadings)
            {
                var availableReadings = MainboardSensorReadingFilter.GetAvailableReadings(readings);

                HardwareLog.Debug($"SuperIO sensor read for chip #{chip.Index} returned {availableReadings.Count} available reading(s) from {readings.Count} raw reading(s), board-aware={hasBoardAwareReadings}.");

                return availableReadings;
            }

            var profile                 = FindBoardProfile(chip);
            var mappedReadings          = profile.Apply(_options.Mainboard, chip, readings, _options.IncludeHiddenSensors);
            var availableMappedReadings = MainboardSensorReadingFilter.GetAvailableReadings(mappedReadings);

            HardwareLog.Debug($"Applied SuperIO board profile '{profile.GetType().Name}' to chip #{chip.Index}: input={readings.Count}, mapped={mappedReadings.Count}, available={availableMappedReadings.Count}.");

            LogMappedReadings(profile.GetType().Name, chip, availableMappedReadings);

            return availableMappedReadings;
        }

        /// <summary>
        /// Processes supports for the super I/O component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Supports(MainboardChipDevice chip)
        {
            return chip != null && _providers.Any(provider => provider.Supports(chip));
        }

        /// <summary>
        /// Attempts to read register.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="registerSpace">The register space used by the operation.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="bank">The bank used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadRegister(
            MainboardChipDevice chip,
            MainboardChipRegisterSpace registerSpace,
            byte registerIndex,
            byte bank,
            MainboardChipRegisterAccessFlags flags,
            out byte value)
        {
            if (chip == null)
            {
                value = 0;

                return false;
            }

            return _access.TryReadRegister(chip.Index, registerSpace, registerIndex, bank, flags, out value, out _);
        }

        /// <summary>
        /// Creates default providers.
        /// </summary>
        /// <returns>The newly created default providers entries.</returns>
        public static IReadOnlyList<ISuperIOSensorProvider> CreateDefaultProviders()
        {
            return CreateDefaultProviders(MainboardIdentity.Empty);
        }

        /// <summary>
        /// Creates default board profiles.
        /// </summary>
        /// <returns>The newly created default board profiles entries.</returns>
        public static IReadOnlyList<ISuperIOBoardProfile> CreateDefaultBoardProfiles()
        {
            return SuperIOBoardProfileDatabase.CreateDefaultProfiles();
        }

        /// <summary>
        /// Creates default mainboard identity provider.
        /// </summary>
        /// <returns>A new default mainboard identity provider instance.</returns>
        public static IMainboardIdentityProvider CreateDefaultMainboardIdentityProvider()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return WindowsSmbiosMainboardIdentityProvider.Instance;
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return LinuxSmbiosMainboardIdentityProvider.Instance;
            }

            return NullMainboardIdentityProvider.Instance;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the built-in sensor providers for the reported mainboard.
        /// </summary>
        /// <param name="mainboard">The mainboard identity used to select hardware layouts.</param>
        /// <returns>The built-in sensor providers.</returns>
        private static IReadOnlyList<ISuperIOSensorProvider> CreateDefaultProviders(MainboardIdentity mainboard)
        {
            return new ISuperIOSensorProvider[]
            {
                new NuvotonNct6795DSensorProvider(),
                new NuvotonNct6687DSensorProvider(mainboard),
                new NuvotonNct61xxSensorProvider(),
                new IteSensorProvider(),
                new FintekSensorProvider(),
                new SmscLpc47SensorProvider(),
                new NationalPc873xxSensorProvider(),
                new WinbondSensorProvider(),
                new ViaVt1211SensorProvider(),
            };
        }

        /// <summary>
        /// Normalizes board specific chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The normalized board specific chip value.</returns>
        private MainboardChipDevice NormalizeBoardSpecificChip(MainboardChipDevice chip)
        {
            var normalized = Nct6687DLayout.Normalize(chip, _options.Mainboard);

            if (!ReferenceEquals(normalized, chip))
            {
                var productName = _options.Mainboard?.ProductName ?? string.Empty;

                HardwareLog.Debug($"Normalized NCT6687D chip layout for mainboard '{productName}': chip #{chip.Index}, {chip.Identity.ChipName} -> {normalized.Identity.ChipName}.");
            }

            return normalized;
        }

        /// <summary>
        /// Processes find board profile for the super I/O component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The value produced by find board profile.</returns>
        private ISuperIOBoardProfile FindBoardProfile(MainboardChipDevice chip)
        {
            lock (_boardProfileSyncRoot)
            {
                if (_boardProfilesByChipIndex.TryGetValue(chip.Index, out var cached)
                 && cached.Matches(chip, _options.Mainboard, _options.BoardProfiles))
                {
                    return cached.Profile;
                }

                ISuperIOBoardProfile bestProfile = GenericSuperIOBoardProfile.Instance;
                var                  bestScore   = SuperIOBoardProfileSelectionScores.Generic;

                // A new chip or changed selection context requires a fresh compatibility check.
                foreach (var profile in _options.BoardProfiles)
                {
                    if (!profile.Supports(_options.Mainboard, chip))
                    {
                        continue;
                    }

                    var score = SuperIOBoardProfileSelectionScores.GetScore(profile);

                    if (score > bestScore)
                    {
                        bestProfile = profile;
                        bestScore   = score;
                    }
                }

                _boardProfilesByChipIndex[chip.Index] = new SuperIOBoardProfileCacheEntry(
                    chip,
                    _options.Mainboard,
                    _options.BoardProfiles,
                    bestProfile);

                HardwareLog.Debug($"Selected SuperIO board profile '{bestProfile.GetType().Name}' for chip #{chip.Index} with score {bestScore}.");

                return bestProfile;
            }
        }

        /// <summary>
        /// Processes log provider readings for the super I/O component.
        /// </summary>
        /// <param name="providerName">The provider name used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private static void LogProviderReadings(string providerName, MainboardChipDevice chip, IReadOnlyList<MainboardSensorReading> readings)
        {
            HardwareLog.Debug($"SuperIO sensor provider '{providerName}' returned {readings.Count} reading(s) for chip #{chip.Index}.");

            foreach (var reading in readings)
            {
                HardwareLog.Trace(CreateSensorTraceMessage("provider", providerName, reading));
            }
        }

        /// <summary>
        /// Processes log mapped readings for the super I/O component.
        /// </summary>
        /// <param name="profileName">The profile name used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private static void LogMappedReadings(string profileName, MainboardChipDevice chip, IReadOnlyList<MainboardSensorReading> readings)
        {
            foreach (var reading in readings)
            {
                HardwareLog.Trace(CreateSensorTraceMessage("profile", profileName, reading));
            }
        }

        /// <summary>
        /// Creates sensor trace message.
        /// </summary>
        /// <param name="sourceKind">The source kind used by the operation.</param>
        /// <param name="sourceName">The source name used by the operation.</param>
        /// <param name="reading">The reading used by the operation.</param>
        /// <returns>A new sensor trace message instance.</returns>
        private static string CreateSensorTraceMessage(string sourceKind, string sourceName, MainboardSensorReading reading)
        {
            var valueText = reading.Value.HasValue ? reading.Value.Value.ToString("0.###") : "n/a";

            return $"SuperIO sensor trace: {sourceKind}='{sourceName}', chip=#{reading.ChipIndex}, chipName='{reading.ChipName}', profile='{reading.ProfileName}', id='{reading.SensorID}', type={reading.SensorType}, name='{reading.Name}', register=0x{reading.Register:X3}, raw=0x{reading.RawValue:X4}, value={valueText} {reading.Unit}.";
        }

        #endregion
    }
}
