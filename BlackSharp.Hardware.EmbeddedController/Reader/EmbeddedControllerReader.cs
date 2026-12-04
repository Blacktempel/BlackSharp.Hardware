// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.BoardProfiles;
using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Reader;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Provider.EmbeddedControllerHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.EmbeddedController.Reader
{
    /// <summary>
    /// Reads embedded controller data from the underlying device or platform.
    /// </summary>
    public sealed class EmbeddedControllerReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public EmbeddedControllerReader(IMainboardChipAccess access)
            : this(access, CreateDefaultProviders(), null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public EmbeddedControllerReader(IMainboardChipAccess access, EmbeddedControllerReaderOptions options)
            : this(access, CreateDefaultProviders(), options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="providers">The providers used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public EmbeddedControllerReader(
            IMainboardChipAccess access,
            IEnumerable<IEmbeddedControllerSensorProvider> providers,
            EmbeddedControllerReaderOptions options)
        {
            _access    = access               ?? throw new ArgumentNullException(nameof(access   ));
            _providers = providers?.ToArray() ?? throw new ArgumentNullException(nameof(providers));

            _options                             = options ?? new EmbeddedControllerReaderOptions();
            _options.Mainboard                 ??= MainboardIdentity.Empty;
            _options.MainboardIdentityProvider ??= SuperIOReader.CreateDefaultMainboardIdentityProvider();
            _options.BoardProfiles             ??= EmbeddedControllerBoardProfileDatabase.CreateDefaultProfiles();
            _options.ExternalAccess            ??= CreateDefaultExternalAccess(access);
            _options.SmiAccess                 ??= CreateDefaultSmiAccess(access);

            // Board profiles depend on SMBIOS identity, but an explicitly supplied identity must win for remote and
            // diagnostic callers.
            if (_options.Mainboard.IsEmpty)
            {
                _options.Mainboard = _options.MainboardIdentityProvider.GetMainboardIdentityOrEmpty();
            }

            HardwareLog.Debug($"EmbeddedControllerReader initialized: providers={_providers.Count}, profiles={_options.BoardProfiles.Count}, mainboard='{_options.Mainboard.Manufacturer} {_options.Mainboard.ProductName}'.");
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMainboardChipAccess                             _access;

        /// <summary>
        /// Stores the known providers entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<IEmbeddedControllerSensorProvider> _providers;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly EmbeddedControllerReaderOptions                  _options;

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

            HardwareLog.Debug($"Embedded controller sensor read started for {chips.Count} chip(s).");

            foreach (var chip in chips)
            {
                // A machine can expose multiple controller functions; keep each chip's profile and provider selection
                // independent before combining their public readings.
                readings.AddRange(ReadSensors(chip));
            }

            HardwareLog.Info($"Embedded controller sensor read finished: chips={chips.Count}, readings={readings.Count}.");

            return readings;
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="chip"/> is <see langword="null"/>.
        /// </exception>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(MainboardChipDevice chip)
        {
            if (chip == null)
            {
                throw new ArgumentNullException(nameof(chip));
            }

            var readings = new List<MainboardSensorReading>();

            HardwareLog.Debug($"Reading embedded controller sensors for chip #{chip.Index}: vendor={chip.Identity.VendorName}({chip.Identity.Vendor}), chip={chip.Identity.ChipName}({chip.Identity.Chip}).");

            // Query every compatible sensor provider and merge its raw readings for later board mapping.
            foreach (var provider in _providers)
            {
                if (!provider.Supports(chip))
                {
                    continue;
                }

                var providerName = provider.GetType().Name;

                // Providers return raw, provider-specific readings. Board mapping is deliberately deferred until all
                // compatible sources have contributed their data.
                var providerReadings = provider.ReadSensors(_access, _options.Mainboard, chip, _options);

                readings.AddRange(providerReadings);

                LogProviderReadings(providerName, chip, providerReadings);
            }

            var profile = FindBoardProfile(chip);

            // The selected profile assigns board-specific names/scales and hides unsupported channels. Filtering occurs
            // afterwards so profile-derived availability flags are respected.
            var mappedReadings = profile == null
                ? readings
                : profile.Apply(_options.Mainboard, chip, readings, _options.IncludeHiddenSensors);

            var availableReadings = MainboardSensorReadingFilter.GetAvailableReadings(mappedReadings);

            HardwareLog.Debug($"Embedded controller sensor read for chip #{chip.Index} returned {availableReadings.Count} available reading(s) from {readings.Count} raw reading(s), profile='{profile?.GetType().Name ?? "none"}'.");

            return availableReadings;
        }

        /// <summary>
        /// Processes supports for the embedded controller component.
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
        /// Creates default providers.
        /// </summary>
        /// <returns>The newly created default providers entries.</returns>
        public static IReadOnlyList<IEmbeddedControllerSensorProvider> CreateDefaultProviders()
        {
            return new IEmbeddedControllerSensorProvider[]
            {
                new DellBiosEmbeddedControllerSensorProvider(),
                new AcpiEmbeddedControllerSensorProvider(),
                new AsusBoardEmbeddedControllerSensorProvider(),
                new AsusEmbeddedControllerSensorProvider(),
            };
        }

        /// <summary>
        /// Creates default external access.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>A new default external access instance.</returns>
        public static IAcpiEmbeddedControllerExternalAccess CreateDefaultExternalAccess(IMainboardChipAccess access)
        {
            // Retain every viable path because a controller may mix direct driver access with vendor mailbox registers.
            var accessors = new List<IAcpiEmbeddedControllerExternalAccess>();

            if (access is IAcpiEmbeddedControllerExternalAccess externalAccess)
            {
                accessors.Add(externalAccess);
            }

            if (access is DriverMainboardChipAccess driverAccess)
            {
                accessors.Add(new DriverHardwareAccess(driverAccess.Device));
            }

            if (PlatformOperatingSystem.IsWindows())
            {
                accessors.Add(new WindowsAsusAcpiEmbeddedControllerExternalAccess());
                accessors.Add(new WindowsToshibaTvalzFanAccess());
            }

            return accessors.Count == 1
                 ? accessors[0]
                 : new CompositeAcpiEmbeddedControllerExternalAccess(accessors.ToArray());
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates default SMI access.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>A new default SMI access instance.</returns>
        internal static ISmiCallAccess CreateDefaultSmiAccess(IMainboardChipAccess access)
        {
            if (access is ISmiCallAccess smiAccess)
            {
                return smiAccess;
            }

            if (access is DriverMainboardChipAccess driverAccess)
            {
                return new DriverHardwareAccess(driverAccess.Device);
            }

            return null;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes find board profile for the embedded controller component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The value produced by find board profile.</returns>
        private ISuperIOBoardProfile FindBoardProfile(MainboardChipDevice chip)
        {
            ISuperIOBoardProfile bestProfile = null;
            var bestScore   = int.MinValue;

            // Evaluate all compatible board profiles and retain the match with the highest explicit priority.
            foreach (var profile in _options.BoardProfiles)
            {
                if (!profile.Supports(_options.Mainboard, chip))
                {
                    continue;
                }

                var score = profile is ISuperIOBoardProfileSelectionPriority selectionPriority
                    ? selectionPriority.SelectionScore
                    : 0;

                // Multiple family and board-specific profiles can match; the explicit selection score gives the most
                // specific profile precedence without relying on database order.
                if (bestProfile == null || score > bestScore)
                {
                    bestProfile = profile;
                    bestScore   = score;
                }
            }

            return bestProfile;
        }

        /// <summary>
        /// Processes log provider readings for the embedded controller component.
        /// </summary>
        /// <param name="providerName">The provider name used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private static void LogProviderReadings(
            string providerName,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardSensorReading> readings)
        {
            HardwareLog.Debug($"Embedded controller sensor provider '{providerName}' returned {readings.Count} reading(s) for chip #{chip.Index}.");

            foreach (var reading in readings)
            {
                var valueText = reading.Value.HasValue ? reading.Value.Value.ToString("0.###") : "n/a";

                HardwareLog.Trace($"Embedded controller sensor trace: provider='{providerName}', chip=#{reading.ChipIndex}, chipName='{reading.ChipName}', profile='{reading.ProfileName}', id='{reading.SensorID}', type={reading.SensorType}, name='{reading.Name}', register=0x{reading.Register:X3}, raw=0x{reading.RawValue:X4}, value={valueText} {reading.Unit}.");
            }
        }

        #endregion
    }
}
