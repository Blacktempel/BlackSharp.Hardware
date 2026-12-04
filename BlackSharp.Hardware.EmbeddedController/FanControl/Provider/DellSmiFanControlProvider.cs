// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.FanControl.Dell;
using BlackSharp.Hardware.EmbeddedController.Options;
using BlackSharp.Hardware.EmbeddedController.Profiles;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Interfaces;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Provider;

namespace BlackSharp.Hardware.EmbeddedController.FanControl.Provider
{
    /// <summary>
    /// Exposes Dell SMI fan presets and owns their global firmware-control session.
    /// </summary>
    public sealed class DellSmiFanControlProvider :
        ISuperIOSensorProvider,
        IMainboardBoardAwareFanControlProvider<IMainboardChipAccess, MainboardIdentity, MainboardChipDevice>,
        IMainboardFanControlModeProvider<IMainboardChipAccess, MainboardChipDevice>,
        IMainboardFanControlRestorationProvider
    {
        #region Constructor

        /// <summary>
        /// Creates a Dell SMI provider with default profile-selection options.
        /// </summary>
        public DellSmiFanControlProvider()
            : this(new EmbeddedControllerFanControlOptions())
        {
        }

        /// <summary>
        /// Copies the profile-selection options and stores the configured firmware transport.
        /// </summary>
        /// <param name="options">The board identity, profile overrides and optional SMI transport.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
        public DellSmiFanControlProvider(EmbeddedControllerFanControlOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _options = new EmbeddedControllerFanControlOptions();

            EmbeddedControllerOptionsBase.CopyTo(options, _options);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the preset-control channels produced by this provider.
        /// </summary>
        private const string ChannelIDPrefix = "DELL.SMI.FAN";

        /// <summary>
        /// Stores the Dell fan names indexed by the firmware fan number.
        /// </summary>
        private static readonly string[] s_fanNames =
        {
            "CPU Fan", "Mainboard Fan", "GPU Fan", "Power Supply Fan",
            "Chipset Fan", "Memory Fan", "PCI Fan", "HDD Fan",
        };

        /// <summary>
        /// Selects the Dell SMI profile and its eight firmware fan indices.
        /// </summary>
        private static readonly EmbeddedControllerProfile<byte>[] s_profiles =
        {
            new EmbeddedControllerProfile<byte>(
                "Dell/Alienware SMI fan control",
                new[] { DellSmiEmbeddedControllerProfileDetector.ProfileID },
                Array.Empty<string>(),
                Array.Empty<string>(),
                new byte[] { 0, 1, 2, 3, 4, 5, 6, 7 }),
        };

        /// <summary>
        /// Serializes discovery, control requests and restoration for the bound platform.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the provider-owned profile-selection options.
        /// </summary>
        private readonly EmbeddedControllerFanControlOptions _options;

        /// <summary>
        /// Stores a bit mask of discovered Dell fan indices for each chip.
        /// </summary>
        private readonly Dictionary<uint, byte> _discoveredFans = new();

        /// <summary>
        /// Stores the mainboard access instance bound by the first discovery request.
        /// </summary>
        private IMainboardChipAccess _mainboardAccess;

        /// <summary>
        /// Owns the global Dell firmware fan-control state for the bound platform.
        /// </summary>
        private DellSmiFanControlSession _session;

        /// <summary>
        /// Indicates that discovery and new control requests have been closed.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return chip != null
                && chip.Identity.Vendor == MainboardChipVendor.AcpiEmbeddedController
                && chip.Info.AccessKind == MainboardChipAccessKind.AcpiEc;
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            return Array.Empty<MainboardSensorReading>();
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            return GetFanControls(access, _options.Mainboard, chip);
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip)
        {
            lock (_syncRoot)
            {
                if (_disposed || !Supports(chip) || !TryBindSession(access))
                {
                    return Array.Empty<MainboardFanControlChannel>();
                }

                if (_options.ProfileIDs.TryGetValue(chip.Index, out var selectedProfileID)
                 && selectedProfileID != DellSmiEmbeddedControllerProfileDetector.ProfileID)
                {
                    return Array.Empty<MainboardFanControlChannel>();
                }

                var profile = EmbeddedControllerProfileSelector.Find(
                    mainboard ?? MainboardIdentity.Empty, chip, _options.ProfileIDs, _session.Access, s_profiles);

                if (profile == null)
                {
                    return Array.Empty<MainboardFanControlChannel>();
                }

                var channels = new List<MainboardFanControlChannel>();

                // Read each profile fan index and create a channel for every successful firmware response.
                foreach (var fanIndex in profile.Descriptors)
                {
                    if (!_session.TryReadLevel(fanIndex, out var level))
                    {
                        continue;
                    }

                    channels.Add(CreateChannel(chip, mainboard ?? MainboardIdentity.Empty, profile.Name, fanIndex, level));

                    _discoveredFans.TryGetValue(chip.Index, out var fanMask);
                    _discoveredFans[chip.Index] = (byte)(fanMask | (1 << fanIndex));
                }

                return channels;
            }
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDuty(IMainboardChipAccess access, MainboardChipDevice chip, string channelID, byte duty)
        {
            lock (_syncRoot)
            {
                if (!TryGetFanIndex(access, chip, channelID, out var fanIndex))
                {
                    return false;
                }

                var level = (int)Math.Round(duty * DellSmiFanControlSession.MaximumManualLevel / (double)byte.MaxValue);

                return _session.TrySetLevel(fanIndex, level);
            }
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(IMainboardChipAccess access, MainboardChipDevice chip, string channelID)
        {
            lock (_syncRoot)
            {
                return TryGetFanIndex(access, chip, channelID, out var fanIndex)
                    && (_session.CurrentMode == MainboardFanControlMode.ManualDuty || _session.TryReadLevel(fanIndex, out _))
                    && _session.TrySetAutomatic();
            }
        }

        /// <inheritdoc/>
        public bool TrySetFanControlMode(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            string channelID,
            MainboardFanControlMode mode)
        {
            lock (_syncRoot)
            {
                switch (mode)
                {
                    case MainboardFanControlMode.AutomaticTemperature:
                        return TrySetAutomaticFanControl(access, chip, channelID);
                    case MainboardFanControlMode.ManualDuty:
                        return TryGetFanIndex(access, chip, channelID, out var fanIndex)
                            && _session.TrySetManual(fanIndex);
                    default:
                        return false;
                }
            }
        }

        /// <inheritdoc/>
        public bool CanRestoreFanControl(MainboardFanControlChannel channel)
        {
            lock (_syncRoot)
            {
                return channel != null
                    && TryGetDiscoveredFanIndex(channel.ChipIndex, channel.ChannelID, out _);
            }
        }

        /// <inheritdoc/>
        public bool TryRestoreFanControl(MainboardFanControlChannel channel)
        {
            lock (_syncRoot)
            {
                return CanRestoreFanControl(channel) && TryRestoreFanControls(channel.ChipIndex);
            }
        }

        /// <inheritdoc/>
        public bool TryRestoreFanControls(uint chipIndex)
        {
            lock (_syncRoot)
            {
                return !_discoveredFans.ContainsKey(chipIndex)
                    || _session.CurrentMode != MainboardFanControlMode.ManualDuty
                    || _session.TrySetAutomatic();
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            lock (_syncRoot)
            {
                _disposed = true;
                _session?.Dispose();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a channel with the reported preset and the session's last selected global mode.
        /// </summary>
        /// <param name="chip">The detected chip.</param>
        /// <param name="mainboard">The board identity attached to the channel.</param>
        /// <param name="profileName">The selected Dell profile name.</param>
        /// <param name="fanIndex">The zero-based firmware fan index.</param>
        /// <param name="level">The current firmware fan-level response.</param>
        /// <returns>The channel and its supported manual and automatic modes.</returns>
        private MainboardFanControlChannel CreateChannel(
            MainboardChipDevice chip,
            MainboardIdentity mainboard,
            string profileName,
            byte fanIndex,
            byte level)
        {
            var channel = new MainboardFanControlChannel
            {
                ChipIndex           = chip.Index,
                Vendor              = chip.Identity.Vendor,
                Chip                = chip.Identity.Chip,
                VendorName          = chip.Identity.VendorName,
                ChipName            = chip.Identity.ChipName,
                ProfileName         = profileName,
                BoardVendor         = mainboard.Manufacturer,
                BoardName           = mainboard.ProductName,
                RawChipID           = chip.Info.RawChipID,
                RequiredRawChipID   = DellSmiEmbeddedControllerProfileDetector.ProfileID,
                FanControlWriteKind = "Preset",
                FanControlTransport = AcpiEmbeddedControllerExternalAccessKind.SmiCall.ToString(),
                ChannelID           = CreateChannelID(fanIndex),
                SensorID            = $"ACPI.EC.FAN{fanIndex + 1}",
                Name                = s_fanNames[fanIndex],
                ControlFamily       = "Dell SMI",
                WriteSafetyNote     = HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited)
                                    + " " + HardwareTextTranslation.GetText(HardwareTextKey.DellGlobalFanControlSafetyNote),
                ChannelIndex        = fanIndex,
                ManualDutyRegister  = DellSmiFanControlSession.WriteLevelCommand,
                CurrentMode         = _session.CurrentMode,
                SupportedModes      = new[] { MainboardFanControlMode.ManualDuty, MainboardFanControlMode.AutomaticTemperature },
                IsWriteRestricted   = true,
                CanSetManualDuty    = true,
                CanSetAutomaticMode = true,
                Registers           = new[]
                {
                    new MainboardFanControlRegister
                    {
                        Name      = "Manual",
                        ValueName = "Preset",
                        Register  = DellSmiFanControlSession.WriteLevelCommand,
                        CanWrite  = true,
                    },
                },
            };

            if (level <= DellSmiFanControlSession.MaximumManualLevel)
            {
                channel.CurrentDutyRaw     = (byte)Math.Round(level * byte.MaxValue / (double)DellSmiFanControlSession.MaximumManualLevel);
                channel.CurrentDutyPercent = level * 100.0 / DellSmiFanControlSession.MaximumManualLevel;
            }

            return channel;
        }

        /// <summary>
        /// Formats the stable control identifier for one Dell firmware fan.
        /// </summary>
        /// <param name="fanIndex">The zero-based firmware fan index.</param>
        /// <returns>The provider-prefixed channel identifier.</returns>
        private static string CreateChannelID(byte fanIndex)
        {
            return $"{ChannelIDPrefix}{fanIndex + 1}";
        }

        /// <summary>
        /// Binds the first mainboard access to a single firmware session and rejects other access instances.
        /// </summary>
        /// <param name="access">The mainboard access requesting discovery.</param>
        /// <returns>Whether the provider has an SMI session for the supplied access instance.</returns>
        private bool TryBindSession(IMainboardChipAccess access)
        {
            if (access == null)
            {
                return false;
            }

            if (_session != null)
            {
                return ReferenceEquals(access, _mainboardAccess);
            }

            if (!AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, _options.SmiAccess, out var smiAccess))
            {
                return false;
            }

            _mainboardAccess = access;
            _session = new DellSmiFanControlSession(smiAccess);

            return true;
        }

        /// <summary>
        /// Checks discovery ownership, access identity and the requested channel identifier.
        /// </summary>
        /// <param name="access">The mainboard access requesting a write.</param>
        /// <param name="chip">The chip associated with the requested channel.</param>
        /// <param name="channelID">The requested control identifier.</param>
        /// <param name="fanIndex">Receives the zero-based fan index.</param>
        /// <returns>Whether the request belongs to this provider's active session.</returns>
        private bool TryGetFanIndex(IMainboardChipAccess access, MainboardChipDevice chip, string channelID, out byte fanIndex)
        {
            fanIndex = 0;

            return !_disposed
                && chip != null
                && ReferenceEquals(access, _mainboardAccess)
                && TryGetDiscoveredFanIndex(chip.Index, channelID, out fanIndex);
        }

        /// <summary>
        /// Checks the requested channel identifier against the chip's recorded fan indices.
        /// </summary>
        /// <param name="chipIndex">The chip index recorded by discovery.</param>
        /// <param name="channelID">The requested control identifier.</param>
        /// <param name="fanIndex">Receives the zero-based fan index.</param>
        /// <returns>Whether this provider discovered the requested fan on the supplied chip.</returns>
        private bool TryGetDiscoveredFanIndex(uint chipIndex, string channelID, out byte fanIndex)
        {
            fanIndex = 0;

            return _discoveredFans.TryGetValue(chipIndex, out var fanMask)
                && TryParseFanIndex(channelID, out fanIndex)
                && (fanMask & (1 << fanIndex)) != 0;
        }

        /// <summary>
        /// Matches a channel identifier against the supported Dell fan identifiers.
        /// </summary>
        /// <param name="channelID">The requested control identifier.</param>
        /// <param name="fanIndex">Receives the zero-based fan index.</param>
        /// <returns>Whether the identifier names one of the eight Dell fan slots.</returns>
        private static bool TryParseFanIndex(string channelID, out byte fanIndex)
        {
            // Compare the requested identifier with each supported Dell fan slot's exact identifier.
            for (byte index = 0; index < DellSmiFanControlSession.FanSlotCount; ++index)
            {
                if (string.Equals(channelID, CreateChannelID(index), StringComparison.Ordinal))
                {
                    fanIndex = index;
                    return true;
                }
            }

            fanIndex = 0;
            return false;
        }

        #endregion
    }
}
