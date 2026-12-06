// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Numerics;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Interfaces;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.FanControl.Provider;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.SuperIO.Provider.SuperIOHardwareProvider>;
using MainboardBoardAwareFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardBoardAwareFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Identity.MainboardIdentity, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlConfigurationProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlConfigurationProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlCurveProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlCurveProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlModeProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlModeProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProfile = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProfile<BlackSharp.Hardware.SuperIO.Identity.MainboardIdentity, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardReaderOptionsAwareFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardReaderOptionsAwareFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Identity.MainboardIdentity, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice, BlackSharp.Hardware.SuperIO.FanControl.SuperIOFanControlOptions>;

namespace BlackSharp.Hardware.SuperIO.FanControl
{
    /// <summary>
    /// Provides the super I/O fan control backend implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SuperIOFanControlBackend : IFanControlController
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOFanControlBackend"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public SuperIOFanControlBackend(IMainboardChipAccess access)
            : this(access, CreateDefaultProviders(), null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOFanControlBackend"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readerOptions">The reader options used by the operation.</param>
        public SuperIOFanControlBackend(IMainboardChipAccess access, SuperIOReaderOptions readerOptions)
            : this(access, CreateDefaultProviders(), SuperIOFanControlOptions.FromSuperIOReaderOptions(readerOptions))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOFanControlBackend"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public SuperIOFanControlBackend(IMainboardChipAccess access, SuperIOFanControlOptions options)
            : this(access, CreateDefaultProviders(), options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOFanControlBackend"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="providers">The providers used by the backend. Registered restoration providers are disposed with the backend.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public SuperIOFanControlBackend(IMainboardChipAccess access, IEnumerable<ISuperIOSensorProvider> providers, SuperIOFanControlOptions options)
        {
            _access    = access               ?? throw new ArgumentNullException(nameof(access   ));
            _providers = providers?.ToArray() ?? throw new ArgumentNullException(nameof(providers));

            _options                             = options ?? new SuperIOFanControlOptions();
            _options.Mainboard                 ??= MainboardIdentity.Empty;
            _options.MainboardIdentityProvider ??= SuperIOReader.CreateDefaultMainboardIdentityProvider();
            _options.BoardProfiles             ??= SuperIOReader.CreateDefaultBoardProfiles();

            if (_options.Mainboard.IsEmpty)
            {
                _options.Mainboard = _options.MainboardIdentityProvider.GetMainboardIdentityOrEmpty();
            }

            HardwareLog.Debug($"SuperIOFanControlBackend initialized: providers={_providers.Count}, profiles={_options.BoardProfiles.Count}, writes={_options.EnableFanControlWrites}, curveWrites={_options.EnableFanCurveWrites}, configurationWrites={_options.EnableFanControlConfigurationWrites}, mainboard='{_options.Mainboard.Manufacturer} {_options.Mainboard.ProductName}'.");
        }

        #endregion

        #region Fields

        /// <summary>
        /// Gets the localized fan-control write-disabled notice.
        /// </summary>
        private static string FanControlWritesDisabledNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesDisabledByOptions);

        /// <summary>
        /// Gets the localized fan-curve write-disabled notice.
        /// </summary>
        private static string FanCurveWritesDisabledNote => HardwareTextTranslation.GetText(HardwareTextKey.FanCurveWritesDisabledByOptions);

        /// <summary>
        /// Gets the localized fan-control configuration write-disabled notice.
        /// </summary>
        private static string FanControlConfigurationWritesDisabledNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlConfigurationWritesDisabledByOptions);

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMainboardChipAccess                  _access;

        /// <summary>
        /// Stores the original fan-control states captured during first enumeration.
        /// </summary>
        private readonly Dictionary<string, MainboardFanControlChannel> _initialFanControlStates = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores fan-control channels changed through this backend.
        /// </summary>
        private readonly HashSet<string> _changedFanControlStateKeys = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores the known providers entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<ISuperIOSensorProvider> _providers;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly SuperIOFanControlOptions              _options;

        /// <summary>
        /// Indicates whether the backend is currently restoring fan controls to their initial state.
        /// </summary>
        private bool _restoringFanControls;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            var changedStateKeys = _changedFanControlStateKeys.ToArray();

            _restoringFanControls = true;

            try
            {
                // Restore each changed channel from its recorded initial state.
                for (int i = changedStateKeys.Length - 1; i >= 0; --i)
                {
                    if (_initialFanControlStates.TryGetValue(changedStateKeys[i], out var initialState))
                    {
                        try
                        {
                            TryRestoreFanControl(initialState);
                        }
                        catch (Exception ex)
                        {
                            HardwareLog.Warn($"Fan-control cleanup failed: chip=#{initialState.ChipIndex}, channel='{initialState.ChannelID}', error='{ex.Message}'.");
                        }
                    }
                }
            }
            finally
            {
                _restoringFanControls = false;

                // Dispose each restoration provider and log failures from its cleanup.
                foreach (var provider in _providers.OfType<IMainboardFanControlRestorationProvider>())
                {
                    try
                    {
                        provider.Dispose();
                    }
                    catch (Exception ex)
                    {
                        HardwareLog.Warn($"Fan-control provider cleanup failed: provider='{provider.GetType().Name}', error='{ex.Message}'.");
                    }
                }
            }
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls()
        {
            var controls = new List<MainboardFanControlChannel>();

            if (!_access.TryGetMainboardChips(out var chips, out _))
            {
                return controls;
            }

            HardwareLog.Debug($"SuperIO fan-control enumeration started for {chips.Count} chip(s).");

            foreach (var chip in chips)
            {
                controls.AddRange(GetFanControls(chip));
            }

            HardwareLog.Info($"SuperIO fan-control enumeration finished: chips={chips.Count}, channels={controls.Count}.");

            return controls;
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(MainboardChipDevice chip)
        {
            // Board-specific aliases must be resolved before providers decide whether they support
            // the chip and which register map to expose.
            chip = NormalizeBoardSpecificChip(chip);

            var controls = new List<MainboardFanControlChannel>();

            HardwareLog.Debug($"Enumerating SuperIO fan-control channels for chip #{chip.Index}: vendor={chip.Identity.VendorName}({chip.Identity.Vendor}), chip={chip.Identity.ChipName}({chip.Identity.Chip}).");

            // Query every compatible control provider and merge its channels by stable control identity.
            foreach (var provider in _providers.OfType<MainboardFanControlProvider>())
            {
                var providerName = provider.GetType().Name;
                try
                {
                    if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                    {
                        continue;
                    }

                    HardwareLog.Debug($"SuperIO fan-control provider '{providerName}' supports chip #{chip.Index}.");

                    IReadOnlyList<MainboardFanControlChannel> providerControls;

                    // More specialized provider contracts receive board and policy context; the
                    // base contract remains available for register-only implementations.
                    if (provider is MainboardReaderOptionsAwareFanControlProvider optionsAwareProvider)
                    {
                        providerControls = optionsAwareProvider.GetFanControls(_access, _options.Mainboard, chip, _options);
                    }
                    else if (provider is MainboardBoardAwareFanControlProvider boardAwareProvider)
                    {
                        providerControls = boardAwareProvider.GetFanControls(_access, _options.Mainboard, chip);
                    }
                    else
                    {
                        providerControls = provider.GetFanControls(_access, chip);
                    }

                    providerControls ??= Array.Empty<MainboardFanControlChannel>();

                    controls.AddRange(providerControls);

                    LogFanControlChannels(providerName, chip, providerControls);
                }
                catch (Exception ex)
                {
                    HardwareLog.Warn(
                        $"Fan-control enumeration failed for provider '{providerName}' and chip #{chip.Index}. " +
                        $"Exception={ex.GetType().Name}: {ex.Message}");
                }
            }

            if (controls.Count == 0)
            {
                HardwareLog.Debug($"SuperIO fan-control enumeration for chip #{chip.Index} returned no channels.");

                return controls;
            }

            IReadOnlyList<MainboardFanControlChannel> profiledControls;
            try
            {
                // The board profile assigns connector names and visibility to raw chip channels.
                profiledControls = ApplyBoardProfile(chip, controls);
            }
            catch (Exception ex)
            {
                HardwareLog.Warn(
                    $"Fan-control board-profile application failed for chip #{chip.Index}; keeping raw channels. " +
                    $"Exception={ex.GetType().Name}: {ex.Message}");

                profiledControls = controls;
            }

            var mappedControls = ApplyFanControlOptionGuards(profiledControls);

            // Guards are applied last so every provider observes the same write policy.

            HardwareLog.Debug($"SuperIO fan-control enumeration for chip #{chip.Index} returned {mappedControls.Count} guarded channel(s).");

            LogFanControlChannels("final", chip, mappedControls);

            RememberInitialFanControlStates(mappedControls);

            return mappedControls;
        }

        /// <summary>
        /// Attempts to refresh mutable fan-control state for the known channels.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="controls">The previously discovered controls to update.</param>
        /// <returns>
        /// <see langword="true"/> when a provider performed an in-place state refresh; otherwise,
        /// <see langword="false"/> so the caller can fall back to full enumeration.
        /// </returns>
        public bool TryRefreshFanControlStates(
            MainboardChipDevice chip,
            IReadOnlyList<MainboardFanControlChannel> controls)
        {
            if (chip == null || controls == null || controls.Count == 0)
            {
                return false;
            }

            chip = NormalizeBoardSpecificChip(chip);

            // Dispatch to the matching provider's allocation-free live-state path. Unknown/custom providers keep the
            // established full-enumeration fallback so extending this optimization cannot change their semantics.
            foreach (var provider in _providers.OfType<MainboardFanControlProvider>())
            {
                if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                {
                    continue;
                }

                switch (provider)
                {
                    case NuvotonNct6687DFanControlProvider nct6687DProvider:
                        return nct6687DProvider.TryRefreshFanControlStates(_access, _options.Mainboard, chip, controls);
                    case NuvotonNct6795DFanControlProvider nct6795DProvider:
                        return nct6795DProvider.TryRefreshFanControlStates(_access, chip, controls);
                    case IteFanControlProvider iteProvider:
                        return iteProvider.TryRefreshFanControlStates(_access, chip, controls, _options.EnableFanControlWrites);
                    case FintekFanControlProvider fintekProvider:
                        return fintekProvider.TryRefreshFanControlStates(_access, chip, controls);
                    case WinbondFanControlProvider winbondProvider:
                        return winbondProvider.TryRefreshFanControlStates(_access, chip, controls);
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to set manual fan duty percent.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDutyPercent(MainboardFanControlChannel channel, int dutyPercent)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            dutyPercent = MathEx.Clamp(dutyPercent, 0, 100);

            var duty = (byte)Math.Round(dutyPercent * 255.0 / 100.0);

            return TrySetManualFanDuty(channel.ChipIndex, channel.ChannelID, duty);
        }

        /// <summary>
        /// Attempts to set manual fan duty.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDuty(uint chipIndex, string channelID, byte duty)
        {
            // Enforce the global write gate before resolving a chip or invoking a provider. The
            // first provider that accepts the channel owns the mode transition.
            if (!_options.EnableFanControlWrites)
            {
                HardwareLog.Warn($"Manual fan duty write blocked because fan-control writes are disabled: chip=#{chipIndex}, channel='{channelID}', duty=0x{duty:X2}.");

                return false;
            }

            if (!TryRememberFanControlChange(chipIndex, channelID))
            {
                return false;
            }

            if (!TryFindChip(chipIndex, out var chip))
            {
                return false;
            }

            HardwareLog.Info($"Manual fan duty write requested: chip=#{chipIndex}, channel='{channelID}', duty=0x{duty:X2}.");

            // Dispatch the manual-duty request to providers until the channel owner accepts it.
            foreach (var provider in _providers.OfType<MainboardFanControlProvider>())
            {
                if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                {
                    continue;
                }

                if (provider.TrySetManualFanDuty(_access, chip, channelID, duty))
                {
                    HardwareLog.Info($"Manual fan duty write succeeded with provider '{provider.GetType().Name}': chip=#{chipIndex}, channel='{channelID}', duty=0x{duty:X2}.");

                    return true;
                }
            }

            HardwareLog.Warn($"Manual fan duty write failed: no provider accepted chip=#{chipIndex}, channel='{channelID}', duty=0x{duty:X2}.");

            return false;
        }

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlMode(MainboardFanControlChannel channel, MainboardFanControlMode mode)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            return TrySetFanControlMode(channel.ChipIndex, channel.ChannelID, mode);
        }

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlMode(uint chipIndex, string channelID, MainboardFanControlMode mode)
        {
            if (!_options.EnableFanControlWrites)
            {
                HardwareLog.Warn($"Fan-control mode write blocked because fan-control writes are disabled: chip=#{chipIndex}, channel='{channelID}', mode={mode}.");

                return false;
            }

            if (!TryRememberFanControlChange(chipIndex, channelID))
            {
                return false;
            }

            if (!TryFindChip(chipIndex, out var chip))
            {
                return false;
            }

            HardwareLog.Info($"Fan-control mode write requested: chip=#{chipIndex}, channel='{channelID}', mode={mode}.");

            // Only providers with explicit mode support participate in this operation.
            foreach (var provider in _providers.OfType<MainboardFanControlModeProvider>())
            {
                if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                {
                    continue;
                }

                if (provider.TrySetFanControlMode(_access, chip, channelID, mode))
                {
                    HardwareLog.Info($"Fan-control mode write succeeded with provider '{provider.GetType().Name}': chip=#{chipIndex}, channel='{channelID}', mode={mode}.");

                    return true;
                }
            }

            HardwareLog.Warn($"Fan-control mode write failed: no provider accepted chip=#{chipIndex}, channel='{channelID}', mode={mode}.");

            return false;
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(MainboardFanControlChannel channel)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            return TrySetAutomaticFanControl(channel.ChipIndex, channel.ChannelID);
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(uint chipIndex, string channelID)
        {
            if (!_options.EnableFanControlWrites)
            {
                HardwareLog.Warn($"Automatic fan-control write blocked because fan-control writes are disabled: chip=#{chipIndex}, channel='{channelID}'.");

                return false;
            }

            if (!TryRememberFanControlChange(chipIndex, channelID))
            {
                return false;
            }

            if (!TryFindChip(chipIndex, out var chip))
            {
                return false;
            }

            HardwareLog.Info($"Automatic fan-control write requested: chip=#{chipIndex}, channel='{channelID}'.");

            // Restore through the owning provider because automatic mode registers are chip-specific.
            foreach (var provider in _providers.OfType<MainboardFanControlProvider>())
            {
                if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                {
                    continue;
                }

                if (provider.TrySetAutomaticFanControl(_access, chip, channelID))
                {
                    HardwareLog.Info($"Automatic fan-control write succeeded with provider '{provider.GetType().Name}': chip=#{chipIndex}, channel='{channelID}'.");

                    return true;
                }
            }

            HardwareLog.Warn($"Automatic fan-control write failed: no provider accepted chip=#{chipIndex}, channel='{channelID}'.");

            return false;
        }

        /// <summary>
        /// Attempts to set fan control curve point.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="pointIndex">The point index used by the operation.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <param name="outputPercent">The output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="channel"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlCurvePoint(MainboardFanControlChannel channel, int pointIndex, int temperatureCelsius, int outputPercent)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            temperatureCelsius = MathEx.Clamp(temperatureCelsius, 0, 255);
            outputPercent      = MathEx.Clamp(outputPercent     , 0, 100);

            var output = (byte)Math.Round(outputPercent * 255.0 / 100.0);

            return TrySetFanControlCurvePoint(channel.ChipIndex, channel.ChannelID, pointIndex, (byte)temperatureCelsius, output);
        }

        /// <summary>
        /// Attempts to set fan control curve point.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="pointIndex">The point index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurvePoint(uint chipIndex, string channelID, int pointIndex, byte temperature, byte output)
        {
            // Curve writes require both the general fan-write permission and the narrower curve
            // permission before any provider or chip access occurs.
            if (!_options.EnableFanControlWrites || !_options.EnableFanCurveWrites)
            {
                HardwareLog.Warn($"Fan-curve point write blocked by options: chip=#{chipIndex}, channel='{channelID}', point={pointIndex}, temperature=0x{temperature:X2}, output=0x{output:X2}.");

                return false;
            }

            if (!TryRememberFanControlChange(chipIndex, channelID))
            {
                return false;
            }

            if (!TryFindChip(chipIndex, out var chip))
            {
                return false;
            }

            HardwareLog.Debug($"Fan-curve point write requested: chip=#{chipIndex}, channel='{channelID}', point={pointIndex}, temperature=0x{temperature:X2}, output=0x{output:X2}.");

            // Dispatch the single curve-point update to the provider owning the requested channel.
            foreach (var provider in _providers.OfType<MainboardFanControlCurveProvider>())
            {
                if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                {
                    continue;
                }

                if (provider.TrySetFanControlCurvePoint(_access, chip, channelID, pointIndex, temperature, output))
                {
                    HardwareLog.Debug($"Fan-curve point write succeeded with provider '{provider.GetType().Name}': chip=#{chipIndex}, channel='{channelID}', point={pointIndex}.");

                    return true;
                }
            }

            HardwareLog.Warn($"Fan-curve point write failed: no provider accepted chip=#{chipIndex}, channel='{channelID}', point={pointIndex}.");

            return false;
        }

        /// <summary>
        /// Attempts to set fan control curve.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="points">The points used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="channel"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlCurve(MainboardFanControlChannel channel, IReadOnlyList<MainboardFanControlCurvePoint> points)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            return TrySetFanControlCurve(channel.ChipIndex, channel.ChannelID, points);
        }

        /// <summary>
        /// Attempts to set fan control curve percent.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <param name="outputPercent">The output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="temperatureCelsius"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="outputPercent"/> is invalid.</exception>
        public bool TrySetFanControlCurvePercent(uint chipIndex, string channelID, IReadOnlyList<int> temperatureCelsius, IReadOnlyList<int> outputPercent)
        {
            // Convert the public Celsius/percent curve into validated raw byte points only after the
            // two lists have been checked for equal length.
            if (temperatureCelsius == null)
            {
                throw new ArgumentNullException(nameof(temperatureCelsius));
            }

            if (outputPercent == null)
            {
                throw new ArgumentNullException(nameof(outputPercent));
            }

            if (temperatureCelsius.Count != outputPercent.Count)
            {
                throw new ArgumentException("Temperature and output point counts must match.", nameof(outputPercent));
            }

            var points = new List<MainboardFanControlCurvePoint>(temperatureCelsius.Count);

            // Convert every percentage-based point into the validated byte representation used by providers.
            for (int i = 0; i < temperatureCelsius.Count; ++i)
            {
                var temperature = MathEx.Clamp(temperatureCelsius[i], 0, 255);
                var output      = MathEx.Clamp(outputPercent[i]     , 0, 100);

                points.Add(new MainboardFanControlCurvePoint
                {
                    PointIndex     = i,
                    TemperatureRaw = (byte)temperature,
                    OutputRaw      = (byte)Math.Round(output * 255.0 / 100.0),
                });
            }

            return TrySetFanControlCurve(chipIndex, channelID, points);
        }

        /// <summary>
        /// Attempts to set fan control curve.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="points">The points used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="points"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlCurve(uint chipIndex, string channelID, IReadOnlyList<MainboardFanControlCurvePoint> points)
        {
            // Route the validated curve to the owning provider while preserving the current settings when the target cannot be resolved.
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            if (!_options.EnableFanControlWrites || !_options.EnableFanCurveWrites)
            {
                HardwareLog.Warn($"Fan-curve write blocked by options: chip=#{chipIndex}, channel='{channelID}', points={points.Count}.");

                return false;
            }

            if (!TryRememberFanControlChange(chipIndex, channelID))
            {
                return false;
            }

            if (!TryFindChip(chipIndex, out var chip))
            {
                return false;
            }

            HardwareLog.Debug($"Fan-curve write requested: chip=#{chipIndex}, channel='{channelID}', points={points.Count}.");

            // Dispatch the complete curve to the first compatible provider that owns the channel.
            foreach (var provider in _providers.OfType<MainboardFanControlCurveProvider>())
            {
                if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                {
                    continue;
                }

                if (provider.TrySetFanControlCurve(_access, chip, channelID, points))
                {
                    HardwareLog.Debug($"Fan-curve write succeeded with provider '{provider.GetType().Name}': chip=#{chipIndex}, channel='{channelID}', points={points.Count}.");

                    return true;
                }
            }

            HardwareLog.Warn($"Fan-curve write failed: no provider accepted chip=#{chipIndex}, channel='{channelID}', points={points.Count}.");

            return false;
        }

        /// <summary>
        /// Attempts to set fan control configuration.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="channel"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlConfiguration(MainboardFanControlChannel channel, MainboardFanControlConfiguration configuration)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            return TrySetFanControlConfiguration(channel.ChipIndex, channel.ChannelID, configuration);
        }

        /// <summary>
        /// Attempts to set fan control configuration.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="configuration"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlConfiguration(uint chipIndex, string channelID, MainboardFanControlConfiguration configuration)
        {
            // Resolve the provider and channel first so a configuration is never applied to a similarly named fan on another controller.
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (!_options.EnableFanControlWrites || !_options.EnableFanControlConfigurationWrites)
            {
                HardwareLog.Warn($"Fan-control configuration write blocked by options: chip=#{chipIndex}, channel='{channelID}'.");

                return false;
            }

            if (!TryRememberFanControlChange(chipIndex, channelID))
            {
                return false;
            }

            if (!TryFindChip(chipIndex, out var chip))
            {
                return false;
            }

            HardwareLog.Debug($"Fan-control configuration write requested: chip=#{chipIndex}, channel='{channelID}'.");

            // Apply the full configuration through the provider responsible for the requested channel.
            foreach (var provider in _providers.OfType<MainboardFanControlConfigurationProvider>())
            {
                if (provider is not ISuperIOSensorProvider sensorProvider || !sensorProvider.Supports(chip))
                {
                    continue;
                }

                if (provider.TrySetFanControlConfiguration(_access, chip, channelID, configuration))
                {
                    HardwareLog.Debug($"Fan-control configuration write succeeded with provider '{provider.GetType().Name}': chip=#{chipIndex}, channel='{channelID}'.");

                    return true;
                }
            }

            HardwareLog.Warn($"Fan-control configuration write failed: no provider accepted chip=#{chipIndex}, channel='{channelID}'.");

            return false;
        }

        /// <summary>
        /// Attempts to restore fan control.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="channel"/> is <see langword="null"/>.
        /// </exception>
        public bool TryRestoreFanControl(MainboardFanControlChannel channel)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            var stateKey = GetFanControlStateKey(channel);

            // Ask each restoration provider whether it owns this channel and restore it through that provider.
            foreach (var provider in _providers.OfType<IMainboardFanControlRestorationProvider>())
            {
                if (!provider.CanRestoreFanControl(channel))
                {
                    continue;
                }

                var providerRestored = provider.TryRestoreFanControl(channel);

                if (providerRestored)
                {
                    _changedFanControlStateKeys.Remove(stateKey);
                }

                return providerRestored;
            }

            if (!_initialFanControlStates.TryGetValue(stateKey, out var initialState))
            {
                HardwareLog.Warn($"Fan-control restore skipped because no original state is available: chip=#{channel.ChipIndex}, channel='{channel.ChannelID}', name='{channel.Name}'.");

                return false;
            }

            HardwareLog.Info($"Fan-control restore requested: chip=#{channel.ChipIndex}, channel='{channel.ChannelID}', name='{channel.Name}', originalMode={initialState.CurrentMode}.");

            if (TryFindChip(channel.ChipIndex, out var chip))
            {
                // Restore the original IT8720F PWM byte, including its temperature input or seven-bit duty.
                if (chip.Identity.Chip == MainboardChipModel.IteIT8720F)
                {
                    // Use the ITE provider that supports this detected chip.
                    foreach (var iteProvider in _providers.OfType<IteFanControlProvider>())
                    {
                        if (!iteProvider.Supports(chip))
                        {
                            continue;
                        }

                        if (iteProvider.TryRestoreIT8720FFanControl(_access, chip, initialState))
                        {
                            _changedFanControlStateKeys.Remove(stateKey);

                            return true;
                        }
                    }

                    return false;
                }

                // Find the Fintek provider that holds the original mode and bank registers for this channel.
                foreach (var fintekProvider in _providers.OfType<FintekFanControlProvider>())
                {
                    if (!fintekProvider.Supports(chip)
                     || !fintekProvider.HasOriginalFanControlState(channel.ChipIndex, channel.ChannelIndex))
                    {
                        continue;
                    }

                    var restoredFintekState = fintekProvider.TryRestoreOriginalFanControl(
                        _access,
                        channel.ChipIndex,
                        channel.ChannelIndex);

                    if (restoredFintekState)
                    {
                        _changedFanControlStateKeys.Remove(stateKey);
                    }

                    return restoredFintekState;
                }
            }

            // Restore configuration bytes and mode before the original duty so firmware regains the same control policy.
            bool attempted    = false;
            bool restored     = true;
            var  wasRestoring = _restoringFanControls;

            _restoringFanControls = true;

            try
            {
                if (channel.CanSetConfiguration)
                {
                    attempted = true;
                    restored &= TrySetFanControlConfiguration(channel, CreateFanControlConfiguration(initialState));
                }

                // Restore the original curve points only when the channel supports it and the original state has points.
                if (channel.CanSetCurvePoints && initialState.CurvePoints.Count > 0)
                {
                    attempted = true;
                    restored &= TrySetFanControlCurve(channel, initialState.CurvePoints);
                }

                // Restore the original mode and duty only when the channel supports it and the original state has a known mode.
                if (channel.CanSetManualDuty
                 && initialState.CurrentMode == MainboardFanControlMode.ManualDuty
                 && initialState.CurrentDutyRaw.HasValue)
                {
                    attempted = true;
                    restored &= TrySetManualFanDuty(channel.ChipIndex, channel.ChannelID, initialState.CurrentDutyRaw.Value);
                }
                else if (initialState.CurrentMode != MainboardFanControlMode.Unknown)
                {
                    attempted = true;
                    restored &= TrySetFanControlMode(channel, initialState.CurrentMode);
                }
            }
            finally
            {
                _restoringFanControls = wasRestoring;
            }

            restored &= attempted;

            if (restored)
            {
                _changedFanControlStateKeys.Remove(stateKey);

                HardwareLog.Info($"Fan-control restore completed: chip=#{channel.ChipIndex}, channel='{channel.ChannelID}', name='{channel.Name}'.");
            }
            else
            {
                HardwareLog.Warn($"Fan-control restore did not change anything: chip=#{channel.ChipIndex}, channel='{channel.ChannelID}', name='{channel.Name}'.");
            }

            return restored;
        }

        /// <summary>
        /// Restores recorded channel states and provider-owned state for one chip.
        /// </summary>
        /// <param name="chipIndex">The chip index recorded during fan-control discovery.</param>
        /// <returns>Whether every requested restoration succeeds.</returns>
        public bool TryRestoreFanControls(uint chipIndex)
        {
            bool restored = true;

            // Restore each provider's recorded state for the requested chip.
            foreach (var provider in _providers.OfType<IMainboardFanControlRestorationProvider>())
            {
                try
                {
                    restored &= provider.TryRestoreFanControls(chipIndex);
                }
                catch (Exception ex)
                {
                    restored = false;
                    HardwareLog.Warn($"Fan-control provider restore failed: chip=#{chipIndex}, provider='{provider.GetType().Name}', error='{ex.Message}'.");
                }
            }

            // Restore each changed channel snapshot belonging to the requested chip.
            foreach (var stateKey in _changedFanControlStateKeys.ToArray())
            {
                if (_initialFanControlStates.TryGetValue(stateKey, out var initialState)
                 && initialState.ChipIndex == chipIndex)
                {
                    try
                    {
                        restored &= TryRestoreFanControl(initialState);
                    }
                    catch (Exception ex)
                    {
                        restored = false;
                        HardwareLog.Warn($"Fan-control channel restore failed: chip=#{chipIndex}, channel='{initialState.ChannelID}', error='{ex.Message}'.");
                    }
                }
            }

            return restored;
        }

        /// <summary>
        /// Attempts to set fan control target temperature.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="channel"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlTargetTemperature(MainboardFanControlChannel channel, int temperatureCelsius)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            return TrySetFanControlTargetTemperature(channel.ChipIndex, channel.ChannelID, temperatureCelsius);
        }

        /// <summary>
        /// Attempts to set fan control target temperature.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="temperatureCelsius">The temperature celsius used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlTargetTemperature(uint chipIndex, string channelID, int temperatureCelsius)
        {
            var temperature = (byte)MathEx.Clamp(temperatureCelsius, 0, 255);

            return TrySetFanControlConfiguration(
                chipIndex,
                channelID,
                new MainboardFanControlConfiguration
                {
                    TargetTemperatureRaw     = temperature,
                    TargetTemperatureCelsius = temperature,
                });
        }

        /// <summary>
        /// Attempts to set fan control output limits percent.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="startOutputPercent">The start output percent used by the operation.</param>
        /// <param name="stopOutputPercent">The stop output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="channel"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlOutputLimitsPercent(MainboardFanControlChannel channel, int? startOutputPercent, int? stopOutputPercent)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(nameof(channel));
            }

            return TrySetFanControlOutputLimitsPercent(channel.ChipIndex, channel.ChannelID, startOutputPercent, stopOutputPercent);
        }

        /// <summary>
        /// Attempts to set fan control output limits percent.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="startOutputPercent">The start output percent used by the operation.</param>
        /// <param name="stopOutputPercent">The stop output percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlOutputLimitsPercent(uint chipIndex, string channelID, int? startOutputPercent, int? stopOutputPercent)
        {
            double? start = startOutputPercent.HasValue ? MathEx.Clamp(startOutputPercent.Value, 0, 100) : null;
            double? stop  = stopOutputPercent.HasValue  ? MathEx.Clamp(stopOutputPercent.Value , 0, 100) : null;

            return TrySetFanControlConfiguration(
                chipIndex,
                channelID,
                new MainboardFanControlConfiguration
                {
                    StartOutputPercent = start,
                    StopOutputPercent  = stop,
                });
        }

        /// <summary>
        /// Creates default providers.
        /// </summary>
        /// <returns>The newly created default providers entries.</returns>
        public static IReadOnlyList<ISuperIOSensorProvider> CreateDefaultProviders()
        {
            return new ISuperIOSensorProvider[]
            {
                new NuvotonNct6795DFanControlProvider(),
                new NuvotonNct6687DFanControlProvider(),
                new IteFanControlProvider(),
                new FintekFanControlProvider(),
                new WinbondFanControlProvider(),
            };
        }

        #endregion

        #region Private

        /// <summary>
        /// Remembers a fan-control channel before a write so it can be restored when this backend is disposed.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <returns><see langword="true"/> when a restorable initial state is available.</returns>
        private bool TryRememberFanControlChange(uint chipIndex, string channelID)
        {
            if (_restoringFanControls)
            {
                return true;
            }

            var stateKey = GetFanControlStateKey(chipIndex, channelID);

            if (!_initialFanControlStates.TryGetValue(stateKey, out var initialState))
            {
                HardwareLog.Warn($"Fan-control write blocked because no original state is available: chip=#{chipIndex}, channel='{channelID}'. Enumerate the channel before writing it.");

                return false;
            }

            if (initialState.Chip == MainboardChipModel.IteIT8720F && initialState.IsWriteRestricted)
            {
                return false;
            }

            if (initialState.CurrentMode == MainboardFanControlMode.Unknown
             && WinbondFanControlProvider.SupportsModernFanControlWrites(initialState.Chip))
            {
                if (!TryFindChip(chipIndex, out var chip))
                {
                    return false;
                }

                // Refresh the channel snapshot to see if the original mode is now available.
                GetFanControls(chip);

                if (_initialFanControlStates[stateKey].CurrentMode == MainboardFanControlMode.Unknown)
                {
                    HardwareLog.Warn($"Winbond fan-control write blocked because the original mode is unavailable: chip=#{chipIndex}, channel='{channelID}'.");

                    return false;
                }
            }

            _changedFanControlStateKeys.Add(stateKey);

            return true;
        }

        /// <summary>
        /// Captures the initial fan states and replaces incomplete ITE or Winbond snapshots.
        /// </summary>
        /// <param name="controls">The controls used by the operation.</param>
        private void RememberInitialFanControlStates(IReadOnlyList<MainboardFanControlChannel> controls)
        {
            foreach (var control in controls)
            {
                var key = GetFanControlStateKey(control);

                if (_initialFanControlStates.TryGetValue(key, out var existing))
                {
                    bool iteStateAvailable = control.Chip == MainboardChipModel.IteIT8720F
                                          && existing.IsWriteRestricted
                                          && !control.IsWriteRestricted;

                    bool winbondStateAvailable = existing.CurrentMode == MainboardFanControlMode.Unknown
                                              && control.CurrentMode != MainboardFanControlMode.Unknown
                                              && WinbondFanControlProvider.SupportsModernFanControlWrites(control.Chip);

                    if (!iteStateAvailable && !winbondStateAvailable)
                    {
                        continue;
                    }
                }

                var initialState = CloneFanControlChannel(
                    control,
                    control.LocalizedName,
                    control.ProfileName,
                    control.BoardVendor,
                    control.BoardName);

                initialState.Registers   = CopyRegisters(control.Registers, true);
                initialState.CurvePoints = CopyCurvePoints(control.CurvePoints, true);

                _initialFanControlStates[key] = initialState;
            }
        }

        /// <summary>
        /// Retrieves the stable state key for a fan-control channel.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>The stable state key.</returns>
        private static string GetFanControlStateKey(MainboardFanControlChannel channel)
        {
            return GetFanControlStateKey(channel.ChipIndex, channel.ChannelID);
        }

        /// <summary>
        /// Retrieves the stable state key for a fan-control channel.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <returns>The stable state key.</returns>
        private static string GetFanControlStateKey(uint chipIndex, string channelID)
        {
            return $"{chipIndex}:{channelID}";
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            return control is MainboardFanControlChannel channel
                && TrySetManualFanDutyPercent(channel, dutyPercent);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            if (control is not MainboardFanControlChannel channel)
            {
                return false;
            }

            switch (mode)
            {
                case FanControlMode.ManualDuty:
                    return TrySetFanControlMode(channel, MainboardFanControlMode.ManualDuty);
                case FanControlMode.Automatic:
                    return TrySetAutomaticFanControl(channel);
                case FanControlMode.Curve:
                    return TrySetCurveFanControlMode(channel);
                case FanControlMode.Off:
                    return TrySetFanControlMode(channel, MainboardFanControlMode.Off);
                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetAutomaticFanControl(IFanControl control)
        {
            return control is MainboardFanControlChannel channel
                && TrySetAutomaticFanControl(channel);
        }

        /// <summary>
        /// Attempts to set curve fan control mode.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetCurveFanControlMode(MainboardFanControlChannel channel)
        {
            var supportedModes = channel.SupportedModes ?? Array.Empty<MainboardFanControlMode>();

            if (supportedModes.Contains(MainboardFanControlMode.SmartFanIV))
            {
                return TrySetFanControlMode(channel, MainboardFanControlMode.SmartFanIV);
            }

            if (supportedModes.Contains(MainboardFanControlMode.SmartFanIII))
            {
                return TrySetFanControlMode(channel, MainboardFanControlMode.SmartFanIII);
            }

            return false;
        }

        /// <summary>
        /// Applies board profile.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="controls">The controls used by the operation.</param>
        /// <returns>The apply board profile entries.</returns>
        private IReadOnlyList<MainboardFanControlChannel> ApplyBoardProfile(MainboardChipDevice chip, IReadOnlyList<MainboardFanControlChannel> controls)
        {
            var profile = FindBoardProfile(chip);

            // Board profiles rename/register-map generic channels, except when the direct-PWM provider already supplied authoritative names.
            if (profile != null
             && IsNct6687DRDirectPwmControlSet(controls))
            {
                HardwareLog.Debug($"Skipped sensor board profile '{profile.GetType().Name}' for NCT6687D-R direct PWM fan-control channels on chip #{chip.Index}; keeping provider channel names.");

                return controls;
            }

            if (profile is MainboardFanControlProfile fanControlProfile)
            {
                var mappedCtrls = fanControlProfile.ApplyFanControls(_options.Mainboard, chip, controls);

                HardwareLog.Debug($"Applied fan-control board profile '{profile.GetType().Name}' to chip #{chip.Index}: input={controls.Count}, output={mappedCtrls.Count}.");

                return mappedCtrls;
            }

            if (profile == null)
            {
                HardwareLog.Debug($"No fan-control board profile selected for chip #{chip.Index}; keeping {controls.Count} channel(s).");

                return controls;
            }

            var mappedControls = new List<MainboardFanControlChannel>(controls.Count);

            // Map every channel through the selected board profile while preserving writable unmapped controls.
            foreach (var control in controls)
            {
                var mappedReadings = profile.Apply(_options.Mainboard, chip, new[]
                {
                    new MainboardSensorReading
                    {
                        ChipIndex     = control.ChipIndex,
                        Vendor        = control.Vendor,
                        Chip          = control.Chip,
                        VendorName    = control.VendorName,
                        ChipName      = control.ChipName,
                        SensorType    = MainboardSensorType.Fan,
                        SensorID      = control.SensorID,
                        LocalizedName = control.LocalizedName,
                    },
                });

                if (mappedReadings.Count == 0)
                {
                    if (control.HasWritePath)
                    {
                        mappedControls.Add(control);
                    }

                    continue;
                }

                var mapped = mappedReadings[0];

                mappedControls.Add(CloneFanControlChannel(control, mapped.LocalizedName, mapped.ProfileName, mapped.BoardVendor, mapped.BoardName));
            }

            HardwareLog.Debug($"Applied sensor board profile '{profile.GetType().Name}' to fan-control channels for chip #{chip.Index}: input={controls.Count}, output={mappedControls.Count}.");

            return mappedControls;
        }

        /// <summary>
        /// Determines whether NCT6687DR direct PWM control set.
        /// </summary>
        /// <param name="controls">The controls used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsNct6687DRDirectPwmControlSet(IReadOnlyList<MainboardFanControlChannel> controls)
        {
            foreach (var control in controls)
            {
                if (!string.IsNullOrWhiteSpace(control.ChannelID)
                 && control.ChannelID.StartsWith("NCT6687DR.", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies fan control option guards.
        /// </summary>
        /// <param name="controls">The controls used by the operation.</param>
        /// <returns>The apply fan control option guards entries.</returns>
        private IReadOnlyList<MainboardFanControlChannel> ApplyFanControlOptionGuards(IReadOnlyList<MainboardFanControlChannel> controls)
        {
            if (_options.EnableFanControlWrites
             && _options.EnableFanCurveWrites
             && _options.EnableFanControlConfigurationWrites)
            {
                return controls;
            }

            var guarded = new List<MainboardFanControlChannel>(controls.Count);

            foreach (var control in controls)
            {
                guarded.Add(ApplyFanControlOptionGuards(control));
            }

            return guarded;
        }

        /// <summary>
        /// Applies fan control option guards.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>The value produced by apply fan control option guards.</returns>
        private MainboardFanControlChannel ApplyFanControlOptionGuards(MainboardFanControlChannel channel)
        {
            var canSetManualDuty    = _options.EnableFanControlWrites && channel.CanSetManualDuty;
            var canSetAutomaticMode = _options.EnableFanControlWrites && channel.CanSetAutomaticMode;
            var canSetCurvePoints   = _options.EnableFanControlWrites && _options.EnableFanCurveWrites && channel.CanSetCurvePoints;
            var canSetConfiguration = _options.EnableFanControlWrites && _options.EnableFanControlConfigurationWrites && channel.CanSetConfiguration;
            var hasAnyWritePath     = canSetManualDuty || canSetAutomaticMode || canSetCurvePoints || canSetConfiguration;

            // Publish effective capabilities after applying global safety switches, leaving the provider's raw support untouched.
            return new MainboardFanControlChannel
            {
                ChipIndex                   = channel.ChipIndex,
                Vendor                      = channel.Vendor,
                Chip                        = channel.Chip,
                VendorName                  = channel.VendorName,
                ChipName                    = channel.ChipName,
                ProfileName                 = channel.ProfileName,
                BoardVendor                 = channel.BoardVendor,
                BoardName                   = channel.BoardName,
                RawChipID                   = channel.RawChipID,
                RequiredRawChipID           = channel.RequiredRawChipID,
                FanControlWriteKind         = channel.FanControlWriteKind,
                FanControlTransport         = channel.FanControlTransport,
                ChannelID                   = channel.ChannelID,
                SensorID                    = channel.SensorID,
                LocalizedName               = channel.LocalizedName,
                ControlFamily               = channel.ControlFamily,
                WriteSafetyNote             = CreateGuardedWriteSafetyNote(channel),
                ChannelIndex                = channel.ChannelIndex,
                CurrentDutyRegister         = channel.CurrentDutyRegister,
                ManualDutyRegister          = channel.ManualDutyRegister,
                ModeRegister                = channel.ModeRegister,
                TemperatureSourceRegister   = channel.TemperatureSourceRegister,
                TargetTemperatureRegister   = channel.TargetTemperatureRegister,
                StepUpTimeRegister          = channel.StepUpTimeRegister,
                StepDownTimeRegister        = channel.StepDownTimeRegister,
                StopOutputRegister          = channel.StopOutputRegister,
                StartOutputRegister         = channel.StartOutputRegister,
                StopTimeRegister            = channel.StopTimeRegister,
                CriticalTemperatureRegister = channel.CriticalTemperatureRegister,
                CurrentDutyRaw              = channel.CurrentDutyRaw,
                ManualDutyRaw               = channel.ManualDutyRaw,
                CurrentDutyPercent          = channel.CurrentDutyPercent,
                ManualDutyPercent           = channel.ManualDutyPercent,
                TemperatureSourceRaw        = channel.TemperatureSourceRaw,
                TemperatureSourceName       = channel.TemperatureSourceName,
                TargetTemperatureRaw        = channel.TargetTemperatureRaw,
                TargetTemperatureCelsius    = channel.TargetTemperatureCelsius,
                StepUpTimeRaw               = channel.StepUpTimeRaw,
                StepDownTimeRaw             = channel.StepDownTimeRaw,
                StopOutputRaw               = channel.StopOutputRaw,
                StartOutputRaw              = channel.StartOutputRaw,
                StopTimeRaw                 = channel.StopTimeRaw,
                CriticalTemperatureRaw      = channel.CriticalTemperatureRaw,
                CriticalTemperatureCelsius  = channel.CriticalTemperatureCelsius,
                CurrentMode                 = channel.CurrentMode,
                SupportedModes              = _options.EnableFanControlWrites ? channel.SupportedModes : Array.Empty<MainboardFanControlMode>(),
                Registers                   = hasAnyWritePath ? channel.Registers : CopyRegisters(channel.Registers, false),
                CurvePoints                 = canSetCurvePoints ? channel.CurvePoints : CopyCurvePoints(channel.CurvePoints, false),
                IsWriteRestricted           = channel.IsWriteRestricted || !hasAnyWritePath,
                CanSetManualDuty            = canSetManualDuty,
                CanSetAutomaticMode         = canSetAutomaticMode,
                CanSetCurvePoints           = canSetCurvePoints,
                CanSetConfiguration         = canSetConfiguration,
            };
        }

        /// <summary>
        /// Creates guarded write safety note.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>A new guarded write safety note instance.</returns>
        private string CreateGuardedWriteSafetyNote(MainboardFanControlChannel channel)
        {
            var note = channel.WriteSafetyNote ?? string.Empty;

            if (!_options.EnableFanControlWrites)
            {
                return AppendWriteSafetyNote(note, FanControlWritesDisabledNote);
            }

            if (!_options.EnableFanCurveWrites && channel.CanSetCurvePoints)
            {
                note = AppendWriteSafetyNote(note, FanCurveWritesDisabledNote);
            }

            if (!_options.EnableFanControlConfigurationWrites && channel.CanSetConfiguration)
            {
                note = AppendWriteSafetyNote(note, FanControlConfigurationWritesDisabledNote);
            }

            return note;
        }

        /// <summary>
        /// Processes append write safety note for the super I/O fan control backend component.
        /// </summary>
        /// <param name="existingNote">The existing note used by the operation.</param>
        /// <param name="noteToAppend">The note to append used by the operation.</param>
        /// <returns>The value produced by append write safety note.</returns>
        private static string AppendWriteSafetyNote(string existingNote, string noteToAppend)
        {
            if (string.IsNullOrWhiteSpace(existingNote))
            {
                return noteToAppend;
            }

            if (existingNote.IndexOf(noteToAppend, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return existingNote;
            }

            return existingNote + " " + noteToAppend;
        }

        /// <summary>
        /// Copies registers.
        /// </summary>
        /// <param name="registers">The registers used by the operation.</param>
        /// <param name="canWrite">The can write used by the operation.</param>
        /// <returns>The copy registers entries.</returns>
        private static IReadOnlyList<MainboardFanControlRegister> CopyRegisters(IReadOnlyList<MainboardFanControlRegister> registers, bool canWrite)
        {
            if (registers.Count == 0)
            {
                return registers;
            }

            var result = new MainboardFanControlRegister[registers.Count];

            // Clone each register descriptor and constrain its write flag to the effective backend permission.
            for (int i = 0; i < registers.Count; ++i)
            {
                var register = registers[i];

                result[i] = new MainboardFanControlRegister
                {
                    Name         = register.Name,
                    ValueName    = register.ValueName,
                    Register     = register.Register,
                    RawValue     = register.RawValue,
                    ValuePercent = register.ValuePercent,
                    ValueCelsius = register.ValueCelsius,
                    CanWrite     = canWrite && register.CanWrite,
                };
            }

            return result;
        }

        /// <summary>
        /// Copies curve points.
        /// </summary>
        /// <param name="points">The points used by the operation.</param>
        /// <param name="canWrite">The can write used by the operation.</param>
        /// <returns>The copy curve points entries.</returns>
        private static IReadOnlyList<MainboardFanControlCurvePoint> CopyCurvePoints(IReadOnlyList<MainboardFanControlCurvePoint> points, bool canWrite)
        {
            if (points.Count == 0)
            {
                return points;
            }

            var result = new MainboardFanControlCurvePoint[points.Count];

            // Clone every curve point and propagate the effective write permission to the returned model.
            for (int i = 0; i < points.Count; ++i)
            {
                var point = points[i];

                result[i] = new MainboardFanControlCurvePoint
                {
                    PointIndex                   = point.PointIndex,
                    TemperatureRegister          = point.TemperatureRegister,
                    OutputRegister               = point.OutputRegister,
                    TemperatureRaw               = point.TemperatureRaw,
                    TemperatureCelsius           = point.TemperatureCelsius,
                    OutputRaw                    = point.OutputRaw,
                    OutputPercent                = point.OutputPercent,
                    CanWrite                     = canWrite && point.CanWrite,
                    IsMonotonicWithPreviousPoint = point.IsMonotonicWithPreviousPoint,
                };
            }

            return result;
        }

        /// <summary>
        /// Creates fan control configuration.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>A new fan control configuration instance.</returns>
        private static MainboardFanControlConfiguration CreateFanControlConfiguration(MainboardFanControlChannel channel)
        {
            return new MainboardFanControlConfiguration
            {
                TemperatureSourceRaw   = channel.TemperatureSourceRaw,
                TargetTemperatureRaw   = channel.TargetTemperatureRaw,
                StepUpTimeRaw          = channel.StepUpTimeRaw,
                StepDownTimeRaw        = channel.StepDownTimeRaw,
                StopOutputRaw          = channel.StopOutputRaw,
                StartOutputRaw         = channel.StartOutputRaw,
                StopTimeRaw            = channel.StopTimeRaw,
                CriticalTemperatureRaw = channel.CriticalTemperatureRaw,
            };
        }

        /// <summary>
        /// Processes clone fan control channel for the super I/O fan control backend component.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="name">The name reference for the copied channel.</param>
        /// <param name="profileName">The profile name used by the operation.</param>
        /// <param name="boardVendor">The board vendor used by the operation.</param>
        /// <param name="boardName">The board name used by the operation.</param>
        /// <returns>The value produced by clone fan control channel.</returns>
        private static MainboardFanControlChannel CloneFanControlChannel(
            MainboardFanControlChannel channel,
            LocalizedSensorName name,
            string profileName,
            string boardVendor,
            string boardName)
        {
            return new MainboardFanControlChannel
            {
                ChipIndex                   = channel.ChipIndex,
                Vendor                      = channel.Vendor,
                Chip                        = channel.Chip,
                VendorName                  = channel.VendorName,
                ChipName                    = channel.ChipName,
                ProfileName                 = profileName,
                BoardVendor                 = boardVendor,
                BoardName                   = boardName,
                RawChipID                   = channel.RawChipID,
                RequiredRawChipID           = channel.RequiredRawChipID,
                FanControlWriteKind         = channel.FanControlWriteKind,
                FanControlTransport         = channel.FanControlTransport,
                ChannelID                   = channel.ChannelID,
                SensorID                    = channel.SensorID,
                LocalizedName               = name,
                ControlFamily               = channel.ControlFamily,
                WriteSafetyNote             = channel.WriteSafetyNote,
                ChannelIndex                = channel.ChannelIndex,
                CurrentDutyRegister         = channel.CurrentDutyRegister,
                ManualDutyRegister          = channel.ManualDutyRegister,
                ModeRegister                = channel.ModeRegister,
                TemperatureSourceRegister   = channel.TemperatureSourceRegister,
                TargetTemperatureRegister   = channel.TargetTemperatureRegister,
                StepUpTimeRegister          = channel.StepUpTimeRegister,
                StepDownTimeRegister        = channel.StepDownTimeRegister,
                StopOutputRegister          = channel.StopOutputRegister,
                StartOutputRegister         = channel.StartOutputRegister,
                StopTimeRegister            = channel.StopTimeRegister,
                CriticalTemperatureRegister = channel.CriticalTemperatureRegister,
                CurrentDutyRaw              = channel.CurrentDutyRaw,
                ManualDutyRaw               = channel.ManualDutyRaw,
                CurrentDutyPercent          = channel.CurrentDutyPercent,
                ManualDutyPercent           = channel.ManualDutyPercent,
                TemperatureSourceRaw        = channel.TemperatureSourceRaw,
                TemperatureSourceName       = channel.TemperatureSourceName,
                TargetTemperatureRaw        = channel.TargetTemperatureRaw,
                TargetTemperatureCelsius    = channel.TargetTemperatureCelsius,
                StepUpTimeRaw               = channel.StepUpTimeRaw,
                StepDownTimeRaw             = channel.StepDownTimeRaw,
                StopOutputRaw               = channel.StopOutputRaw,
                StartOutputRaw              = channel.StartOutputRaw,
                StopTimeRaw                 = channel.StopTimeRaw,
                CriticalTemperatureRaw      = channel.CriticalTemperatureRaw,
                CriticalTemperatureCelsius  = channel.CriticalTemperatureCelsius,
                CurrentMode                 = channel.CurrentMode,
                SupportedModes              = channel.SupportedModes,
                Registers                   = channel.Registers,
                CurvePoints                 = channel.CurvePoints,
                IsWriteRestricted           = channel.IsWriteRestricted,
                CanSetManualDuty            = channel.CanSetManualDuty,
                CanSetAutomaticMode         = channel.CanSetAutomaticMode,
                CanSetCurvePoints           = channel.CanSetCurvePoints,
                CanSetConfiguration         = channel.CanSetConfiguration,
            };
        }

        /// <summary>
        /// Processes log fan control channels for the super I/O fan control backend component.
        /// </summary>
        /// <param name="sourceName">The source name used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="controls">The controls used by the operation.</param>
        private static void LogFanControlChannels(string sourceName, MainboardChipDevice chip, IReadOnlyList<MainboardFanControlChannel> controls)
        {
            HardwareLog.Debug($"SuperIO fan-control source '{sourceName}' returned {controls.Count} channel(s) for chip #{chip.Index}.");

            foreach (var control in controls)
            {
                HardwareLog.Trace(CreateFanControlTraceMessage(sourceName, control));
            }
        }

        /// <summary>
        /// Creates fan control trace message.
        /// </summary>
        /// <param name="sourceName">The source name used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>A new fan control trace message instance.</returns>
        private static string CreateFanControlTraceMessage(string sourceName, MainboardFanControlChannel control)
        {
            var currentDutyText = control.CurrentDutyPercent.HasValue ? control.CurrentDutyPercent.Value.ToString("0.###") : "n/a";

            return $"SuperIO fan-control trace: source='{sourceName}', chip=#{control.ChipIndex}, chipName='{control.ChipName}', profile='{control.ProfileName}', id='{control.SensorID}', channel='{control.ChannelID}', name='{control.Name}', mode={control.CurrentMode}, duty={currentDutyText}%, canManual={control.CanSetManualDuty}, canAuto={control.CanSetAutomaticMode}, canCurve={control.CanSetCurvePoints}, restricted={control.IsWriteRestricted}.";
        }

        /// <summary>
        /// Attempts to find chip.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="chip">When this method returns, contains the chip result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryFindChip(uint chipIndex, out MainboardChipDevice chip)
        {
            chip = null;

            if (!_access.TryGetMainboardChips(out var chips, out _))
            {
                return false;
            }

            foreach (var candidate in chips)
            {
                if (candidate.Index == chipIndex)
                {
                    chip = NormalizeBoardSpecificChip(candidate);

                    return true;
                }
            }

            HardwareLog.Warn($"Mainboard chip #{chipIndex} was not found for fan-control operation.");

            return false;
        }

        /// <summary>
        /// Normalizes board specific chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The normalized board specific chip value.</returns>
        private MainboardChipDevice NormalizeBoardSpecificChip(MainboardChipDevice chip)
        {
            var normalized = Nct6687DLayout.Normalize(chip, _options.Mainboard);

            if (chip != null && !ReferenceEquals(normalized, chip))
            {
                var productName = _options.Mainboard?.ProductName ?? string.Empty;

                HardwareLog.Debug($"Normalized NCT6687D fan-control layout for mainboard '{productName}': chip #{chip.Index}, {chip.Identity.ChipName} -> {normalized.Identity.ChipName}.");
            }

            return normalized;
        }

        /// <summary>
        /// Processes find board profile for the super I/O fan control backend component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The value produced by find board profile.</returns>
        private ISuperIOBoardProfile FindBoardProfile(MainboardChipDevice chip)
        {
            // Several profiles can support one chip. Select the most specific match by the common
            // profile scoring rules instead of relying on registration order.
            ISuperIOBoardProfile bestProfile = null;
            var                  bestScore   = SuperIOBoardProfileSelectionScores.Generic;

            // Evaluate all compatible profiles and retain the mapping with the highest explicit score.
            foreach (var profile in _options.BoardProfiles)
            {
                if (!profile.Supports(_options.Mainboard, chip))
                {
                    continue;
                }

                var score = SuperIOBoardProfileSelectionScores.GetScore(profile);

                if (bestProfile == null || score > bestScore)
                {
                    bestProfile = profile;
                    bestScore   = score;
                }
            }

            if (bestProfile != null)
            {
                HardwareLog.Debug($"Selected fan-control board profile '{bestProfile.GetType().Name}' for chip #{chip.Index} with score {bestScore}.");
            }
            else
            {
                HardwareLog.Debug($"Selected no fan-control board profile for chip #{chip.Index}.");
            }

            return bestProfile;
        }

        #endregion
    }
}
