// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Numerics;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Profiles;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Provider;
using static BlackSharp.Hardware.EmbeddedController.Profiles.EmbeddedControllerProfileFactory;
using MainboardFanControlModeProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlModeProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;

namespace BlackSharp.Hardware.EmbeddedController.FanControl.Provider
{
    /// <summary>
    /// Provides ACPI embedded controller fan control services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class AcpiEmbeddedControllerFanControlProvider : ISuperIOSensorProvider, MainboardFanControlProvider, MainboardFanControlModeProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AcpiEmbeddedControllerFanControlProvider"/> class.
        /// </summary>
        public AcpiEmbeddedControllerFanControlProvider()
            : this(new EmbeddedControllerFanControlOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AcpiEmbeddedControllerFanControlProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        public AcpiEmbeddedControllerFanControlProvider(EmbeddedControllerFanControlOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));

            _sensorProvider = new AcpiEmbeddedControllerSensorProvider();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed indexed EC command value used by this component.
        /// </summary>
        private const byte   IndexedEcCommand                  = 0x46;

        /// <summary>
        /// Defines the fixed secondary indexed EC command value used by this component.
        /// </summary>
        private const byte   SecondaryIndexedEcCommand         = 0x48;

        /// <summary>
        /// Defines the fixed compal automatic fan value value used by this component.
        /// </summary>
        private const byte   CompalAutomaticFanValue           = 0x84;

        /// <summary>
        /// Defines the fixed compal legacy automatic fan value value used by this component.
        /// </summary>
        private const byte   CompalLegacyAutomaticFanValue     = 0x04;

        /// <summary>
        /// Defines the fixed direct word fan control maximum target value used by this component.
        /// </summary>
        private const int    DirectWordFanControlMaximumTarget = 4000;

        /// <summary>
        /// Defines the fixed manual duty maximum percent value used by this component.
        /// </summary>
        private const int    ManualDutyMaximumPercent          = 100;

        /// <summary>
        /// Defines the stable prefix used when creating fan control channel ID prefix identifiers.
        /// </summary>
        private const string FanControlChannelIDPrefix         = "ACPI.EC.FANCTRL";

        /// <summary>
        /// Gets the localized notice for the validated device-specific write path.
        /// </summary>
        private static string ExternalFanControlSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited);

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox status register.
        /// </summary>
        private const byte   BiosMailboxStatusRegister         = 0x82;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 0 register.
        /// </summary>
        private const byte   BiosMailboxArgument0Register      = 0x84;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 1 register.
        /// </summary>
        private const byte   BiosMailboxArgument1Register      = 0x85;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 2 register.
        /// </summary>
        private const byte   BiosMailboxArgument2Register      = 0x86;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 3 register.
        /// </summary>
        private const byte   BiosMailboxArgument3Register      = 0x87;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 4 register.
        /// </summary>
        private const byte   BiosMailboxArgument4Register      = 0x88;

        /// <summary>
        /// Defines the fixed BIOS mailbox execute command value used by this component.
        /// </summary>
        private const byte   BiosMailboxExecuteCommand         = 0x2E;

        /// <summary>
        /// Defines the fixed BIOS mailbox set fan command value used by this component.
        /// </summary>
        private const byte   BiosMailboxSetFanCommand          = 0x01;

        /// <summary>
        /// Defines the fixed BIOS mailbox manual mode value value used by this component.
        /// </summary>
        private const byte   BiosMailboxManualModeValue        = 0x03;

        /// <summary>
        /// Defines the fixed BIOS mailbox maximum fan target value used by this component.
        /// </summary>
        private const int    BiosMailboxMaximumFanTarget       = 4000;

        /// <summary>
        /// Defines the fixed SMI fan control command value used by this component.
        /// </summary>
        private const ushort SmiFanControlCommand              = 0x01A3;

        /// <summary>
        /// Defines the fixed SMI fan preset maximum value used by this component.
        /// </summary>
        private const int    SmiFanPresetMaximum               = 2;

        /// <summary>
        /// Defines the stable prefix used when creating sensor ID prefix identifiers.
        /// </summary>
        private const string SensorIDPrefix                    = "ACPI.EC";

        /// <summary>
        /// Identifies the Sony VAIO VGN-F SMI fan-control profile.
        /// </summary>
        private const uint ProfileSonyVaioVgnF                         = 0xF0EC0603;

        /// <summary>
        /// Identifies the BIOS mailbox profile with byte temperatures and word fan readings.
        /// </summary>
        private const uint ProfileBiosMailboxTemperatureAndFan         = 0xF0EC0750;

        /// <summary>
        /// Identifies the controller profile with scaled fan readings.
        /// </summary>
        private const uint ProfileScaledFanTemperature                 = 0xF0EC0770;

        /// <summary>
        /// Identifies the BIOS mailbox profile with byte temperatures and divisor-based fan readings.
        /// </summary>
        private const uint ProfileBiosMailboxTemperatureAndDivisorFan  = 0xF0EC0771;

        /// <summary>
        /// Identifies the BIOS mailbox profile with word fan readings.
        /// </summary>
        private const uint ProfileBiosMailboxFan                       = 0xF0EC0772;

        /// <summary>
        /// Identifies the HP Envy 17 and Pavilion dv6/dv7 fan-control profile.
        /// </summary>
        private const uint ProfileHpEnvy17AndPavilionDv6Dv7            = 0xF0EC0802;

        /// <summary>
        /// Identifies the HP Envy 15 fan-control profile.
        /// </summary>
        private const uint ProfileHpEnvy15                             = 0xF0EC0803;

        /// <summary>
        /// Identifies the Valve Steam Deck fan-control profile.
        /// </summary>
        private const uint ProfileValveSteamDeck                       = 0xFE0DEC01;

        /// <summary>
        /// Defines the fixed profile BIOS mailbox preset value used by this component.
        /// </summary>
        private const uint ProfileBiosMailboxPreset                    = 0x000000AB;

        /// <summary>
        /// Stores the known BIOS mailbox preset fan targets entries used by this component.
        /// </summary>
        private static readonly int[] s_biosMailboxPresetFanTargets =
        {
            0,
            2000,
            4000,
        };

        /// <summary>
        /// Stores the known profiles entries used by this component.
        /// </summary>
        private static readonly EmbeddedControllerProfile<AcpiEcDescriptor>[] s_profiles =
        {
            BoardProfile(
                "HP Envy 17 EC fan-control table",
                new[] { "Hewlett-Packard", "HP" },
                new[] { "Envy 17", "ENVY 17", "Pavilion dv6", "Pavilion dv7" },
                DirectWordFanControl(Fan(0, "CPU"), 0xB1, 0xB0, ProfileHpEnvy17AndPavilionDv6Dv7)),
            BoardProfile(
                "HP Envy 15 EC fan-control table",
                new[] { "Hewlett-Packard", "HP" },
                new[] { "Envy 15", "ENVY 15" },
                DirectWordFanControl(Fan(0, "CPU1"), 0xB1, 0xB0, ProfileHpEnvy15),
                DirectWordFanControl(Fan(1, "CPU2"), 0xD1, 0xD0, ProfileHpEnvy15)),
            RawChipProfile(
                "ACPI EC BIOS mailbox word fan control with temperature monitoring",
                ProfileBiosMailboxTemperatureAndFan,
                BiosMailboxWordFanControl(Fan(0, "CPU Fan"), ProfileBiosMailboxTemperatureAndFan),
                BiosMailboxWordFanControl(Fan(1, "GPU1 Fan"), ProfileBiosMailboxTemperatureAndFan),
                BiosMailboxWordFanControl(Fan(2, "GPU2 Fan"), ProfileBiosMailboxTemperatureAndFan)),
            RawChipProfile(
                "ACPI EC BIOS mailbox fan preset control with divisor-based fan readings",
                ProfileBiosMailboxTemperatureAndDivisorFan,
                BiosMailboxPresetFanControl(Fan(0, "Fan 1"), ProfileBiosMailboxTemperatureAndDivisorFan),
                BiosMailboxPresetFanControl(Fan(1, "Fan 2"), ProfileBiosMailboxTemperatureAndDivisorFan),
                BiosMailboxPresetFanControl(Fan(2, "Fan 3"), ProfileBiosMailboxTemperatureAndDivisorFan)),
            RawChipProfile(
                "ACPI EC BIOS mailbox word fan control",
                ProfileBiosMailboxFan,
                BiosMailboxWordFanControl(Fan(0, "CPU Fan"), ProfileBiosMailboxFan),
                BiosMailboxWordFanControl(Fan(1, "GPU1 Fan"), ProfileBiosMailboxFan),
                BiosMailboxWordFanControl(Fan(2, "GPU2 Fan"), ProfileBiosMailboxFan)),
            RawChipProfile(
                "ACPI EC BIOS mailbox preset fan-control table",
                ProfileBiosMailboxPreset,
                BiosMailboxPresetFanControl(Fan(0, "Fan 1"), ProfileBiosMailboxPreset),
                BiosMailboxPresetFanControl(Fan(1, "Fan 2"), ProfileBiosMailboxPreset),
                BiosMailboxPresetFanControl(Fan(2, "Fan 3"), ProfileBiosMailboxPreset),
                BiosMailboxPresetFanControl(Fan(3, "Fan 4"), ProfileBiosMailboxPreset)),
            CreateSmiFanControlProfile("Sony VAIO VGN-F ACPI EC SMI fan-control table", ProfileSonyVaioVgnF),
            RawChipProfile(
                "HP Envy 17/Pavilion dv6/dv7 ACPI EC direct fan-control table",
                ProfileHpEnvy17AndPavilionDv6Dv7,
                DirectWordFanControl(Fan(0, "CPU"), 0xB1, 0xB0, ProfileHpEnvy17AndPavilionDv6Dv7)),
            RawChipProfile(
                "HP Envy 15 ACPI EC direct fan-control table",
                ProfileHpEnvy15,
                DirectWordFanControl(Fan(0, "CPU1"), 0xB1, 0xB0, ProfileHpEnvy15),
                DirectWordFanControl(Fan(1, "CPU2"), 0xD1, 0xD0, ProfileHpEnvy15)),
            RawChipProfile(
                "Valve Steam Deck ACPI EC direct fan-control table",
                ProfileValveSteamDeck,
                DirectWordFanControl(Fan(0, "Fan"), 0xB1, 0xB0, ProfileValveSteamDeck)),
            new EmbeddedControllerProfile<AcpiEcDescriptor>(
                "Compal legacy indexed fan-control table",
                Array.Empty<uint>(),
                Array.Empty<string>(),
                new[] { "ISRAA", "IALAA", "BCL50", "EDL71", "HDL75", "HDL76" },
                new[]
                {
                    CompalIndexedCommandFanControl(
                        Fan(0, "CPU"),
                        IndexedEcCommand,
                        CompalLegacyAutomaticFanValue,
                        false,
                        ProfileScaledFanTemperature),
                }),
            new EmbeddedControllerProfile<AcpiEcDescriptor>(
                "Compal dual indexed fan-control table",
                Array.Empty<uint>(),
                Array.Empty<string>(),
                new[]
                {
                    "IBL80", "NAP00", "NAP10", "PAP00", "PALB0", "QBLB0", "VAR00", "PAR00", "QBR00", "VAS00",
                    "ZAP00", "AAP01", "BAP00", "BAP01", "AAP10", "AAP11", "BAP10", "BAP11", "DDR51", "VAS10",
                },
                new[]
                {
                    CompalIndexedCommandFanControl(
                        Fan(0, "CPU"),
                        IndexedEcCommand,
                        CompalAutomaticFanValue,
                        true,
                        ProfileScaledFanTemperature),
                    CompalIndexedCommandFanControl(
                        Fan(1, "GPU1"),
                        IndexedEcCommand,
                        CompalAutomaticFanValue,
                        true,
                        ProfileScaledFanTemperature),
                }),
            new EmbeddedControllerProfile<AcpiEcDescriptor>(
                "Compal triple indexed fan-control table",
                Array.Empty<uint>(),
                Array.Empty<string>(),
                new[] { "PAR10", "QBR10" },
                new[]
                {
                    CompalIndexedCommandFanControl(
                        Fan(0, "CPU"),
                        IndexedEcCommand,
                        CompalAutomaticFanValue,
                        false,
                        ProfileScaledFanTemperature),
                    CompalIndexedCommandFanControl(
                        Fan(2, "GPU2"),
                        SecondaryIndexedEcCommand,
                        CompalAutomaticFanValue,
                        false,
                        ProfileScaledFanTemperature),
                }),
        };

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly EmbeddedControllerFanControlOptions  _options;

        /// <summary>
        /// Stores the sensor provider state associated with this instance.
        /// </summary>
        private readonly AcpiEmbeddedControllerSensorProvider _sensorProvider;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return _sensorProvider.Supports(chip);
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            return Array.Empty<MainboardSensorReading>();
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip)
        {
            return ReadSensors(access, mainboard, chip, _options);
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            EmbeddedControllerFanControlOptions options)
        {
            var readerOptions = EmbeddedControllerReaderOptions.FromFanControlOptions(options);

            return _sensorProvider.ReadSensors(access, mainboard, chip, readerOptions);
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            return GetFanControls(access, _options.Mainboard, chip, _options);
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip)
        {
            return GetFanControls(access, mainboard, chip, _options);
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            EmbeddedControllerFanControlOptions options)
        {
            // Sensor and fan-control discovery must resolve the same board profile; otherwise a channel could be shown
            // with register semantics that belong to another controller family.
            var profile = EmbeddedControllerProfileSelector.Find(
                mainboard,
                chip,
                options?.ProfileIDs,
                options?.SmiAccess,
                s_profiles);

            if (profile == null)
            {
                return Array.Empty<MainboardFanControlChannel>();
            }

            var channels = new List<MainboardFanControlChannel>();

            // Convert every writable descriptor supported by this chip into a public fan-control channel.
            foreach (var descriptor in profile.Descriptors)
            {
                // Read-only sensor descriptors intentionally remain visible through telemetry but must not be exposed as
                // fan controls. Some descriptors also restrict writes to particular raw chip IDs.
                if (descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.None
                 || !descriptor.SupportsFanControl(chip.Info.RawChipID))
                {
                    continue;
                }

                var channel = CreateFanControlChannel(chip, mainboard, profile, descriptor);

                channels.Add(channel);
            }

            return channels;
        }

        /// <summary>
        /// Attempts to set manual fan duty.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDuty(IMainboardChipAccess access, MainboardChipDevice chip, string channelID, byte duty)
        {
            return TryFindFanControlDescriptor(channelID, out var descriptor)
                && TryWriteManualFanDuty(access, chip, descriptor, duty);
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(IMainboardChipAccess access, MainboardChipDevice chip, string channelID)
        {
            return TryFindFanControlDescriptor(channelID, out var descriptor)
                && TryWriteAutomaticFanControl(access, chip, descriptor);
        }

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlMode(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            string channelID,
            MainboardFanControlMode mode)
        {
            switch (mode)
            {
                case MainboardFanControlMode.AutomaticTemperature:
                    return TrySetAutomaticFanControl(access, chip, channelID);
                case MainboardFanControlMode.ManualDuty:
                    if (!TryFindFanControlDescriptor(channelID, out var descriptor))
                    {
                        return false;
                    }

                    return descriptor.SupportsFanControl(chip.Info.RawChipID);
                default:
                    return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates fan control channel.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>A new fan control channel instance.</returns>
        private static MainboardFanControlChannel CreateFanControlChannel(
            MainboardChipDevice chip,
            MainboardIdentity mainboard,
            EmbeddedControllerProfile<AcpiEcDescriptor> profile,
            AcpiEcDescriptor descriptor)
        {
            string manualValueName;

            // Present the writable value according to protocol semantics: absolute target, preset,
            // or raw PWM duty. The register metadata below is shared by all three forms.
            if (descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.DirectWordTarget
             || descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.BiosMailboxWordTarget)
            {
                manualValueName = "Target";
            }
            else if (descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.BiosMailboxPresetTarget
                  || descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.SmiPresetTarget)
            {
                manualValueName = "Preset";
            }
            else
            {
                manualValueName = "Duty";
            }

            var canSetAutomaticMode = descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.EmbeddedControllerCommand
                                   || descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.DirectWordTarget
                                   || descriptor.FanControlWriteKind == AcpiEcFanControlWriteKind.SmiPresetTarget;

            return new MainboardFanControlChannel
            {
                ChipIndex           = chip.Index,
                Vendor              = chip.Identity.Vendor,
                Chip                = chip.Identity.Chip,
                VendorName          = chip.Identity.VendorName,
                ChipName            = chip.Identity.ChipName,
                ProfileName         = profile.Name,
                BoardVendor         = mainboard.Manufacturer,
                BoardName           = mainboard.ProductName,
                RawChipID           = chip.Info.RawChipID,
                RequiredRawChipID   = descriptor.RequiredFanControlRawChipID,
                FanControlWriteKind = descriptor.FanControlWriteKind.ToString(),
                FanControlTransport = GetFanControlTransportName(descriptor),
                ChannelID           = CreateFanControlChannelID(descriptor),
                SensorID            = descriptor.SensorID,
                Name                = descriptor.Name,
                ControlFamily       = "ACPI EC",
                WriteSafetyNote     = descriptor.MirrorsOtherFanControls
                    ? ExternalFanControlSafetyNote + " " + HardwareTextTranslation.GetText(HardwareTextKey.SharedFanControlCommand)
                    : ExternalFanControlSafetyNote,
                ChannelIndex        = GetDescriptorChannelIndex(descriptor),
                ManualDutyRegister  = descriptor.FanControlManualRegister,
                ModeRegister        = descriptor.FanControlAutomaticRegister,
                CurrentMode         = MainboardFanControlMode.Unknown,
                SupportedModes      = canSetAutomaticMode
                    ? new[] { MainboardFanControlMode.ManualDuty, MainboardFanControlMode.AutomaticTemperature }
                    : new[] { MainboardFanControlMode.ManualDuty },
                Registers           = CreateFanControlRegisters(descriptor, manualValueName),
                IsWriteRestricted   = true,
                CanSetManualDuty    = true,
                CanSetAutomaticMode = canSetAutomaticMode,
            };
        }

        /// <summary>
        /// Retrieves fan control transport name.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>The requested fan control transport name.</returns>
        private static string GetFanControlTransportName(AcpiEcDescriptor descriptor)
        {
            // Route the logical automatic-mode request through the protocol encoded by the board descriptor.
            switch (descriptor.FanControlWriteKind)
            {
                case AcpiEcFanControlWriteKind.EmbeddedControllerCommand:
                    return AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand.ToString();
                case AcpiEcFanControlWriteKind.BiosMailboxWordTarget:
                case AcpiEcFanControlWriteKind.BiosMailboxPresetTarget:
                    return AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo.ToString();
                case AcpiEcFanControlWriteKind.SmiPresetTarget:
                    return AcpiEmbeddedControllerExternalAccessKind.SmiCall.ToString();
                case AcpiEcFanControlWriteKind.DirectWordTarget:
                    return MainboardChipAccessKind.AcpiEc.ToString();
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Creates fan control registers.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="manualValueName">The manual value name used by the operation.</param>
        /// <returns>The newly created fan control registers entries.</returns>
        private static IReadOnlyList<MainboardFanControlRegister> CreateFanControlRegisters(
            AcpiEcDescriptor descriptor,
            string manualValueName)
        {
            return new[]
            {
                new MainboardFanControlRegister
                {
                    Name      = "Manual",
                    ValueName = manualValueName,
                    Register  = descriptor.FanControlManualRegister,
                    CanWrite  = true,
                },
                new MainboardFanControlRegister
                {
                    Name      = "Automatic",
                    ValueName = "Mode",
                    Register  = descriptor.FanControlAutomaticRegister,
                    CanWrite  = true,
                },
            };
        }

        /// <summary>
        /// Attempts to write manual fan duty.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteManualFanDuty(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            byte duty)
        {
            // Reject profiles that do not explicitly cover this firmware ID before any low-level write.
            if (!descriptor.SupportsFanControl(chip.Info.RawChipID))
            {
                return false;
            }

            switch (descriptor.FanControlWriteKind)
            {
                case AcpiEcFanControlWriteKind.EmbeddedControllerCommand:
                    // Route through the profile-selected transport and scale the public duty byte to its raw range.
                    return TryWriteEmbeddedControllerCommand(access, chip, descriptor, ScaleByteToRange(duty, ManualDutyMaximumPercent));
                case AcpiEcFanControlWriteKind.DirectWordTarget:
                    return TryWriteDirectWordFanTarget(access, chip, descriptor, ScaleByteToRange(duty, descriptor.FanControlMaximumRawValue));
                case AcpiEcFanControlWriteKind.BiosMailboxWordTarget:
                    return TryWriteBiosMailboxWordFanTarget(access, chip, descriptor, ScaleByteToRange(duty, descriptor.FanControlMaximumRawValue));
                case AcpiEcFanControlWriteKind.BiosMailboxPresetTarget:
                    return TryWriteBiosMailboxPresetFanTarget(access, chip, descriptor, ScaleByteToRange(duty, descriptor.FanControlMaximumRawValue));
                case AcpiEcFanControlWriteKind.SmiPresetTarget:
                    return TryWriteSmiFanPreset(
                        access,
                        _options,
                        descriptor,
                        ScaleByteToRange(duty, descriptor.FanControlMaximumRawValue));
                default:
                    return false;
            }
        }

        /// <summary>
        /// Attempts to write automatic fan control.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteAutomaticFanControl(IMainboardChipAccess access, MainboardChipDevice chip, AcpiEcDescriptor descriptor)
        {
            if (!descriptor.SupportsFanControl(chip.Info.RawChipID))
            {
                return false;
            }

            switch (descriptor.FanControlWriteKind)
            {
                case AcpiEcFanControlWriteKind.EmbeddedControllerCommand:
                    return TryWriteEmbeddedControllerCommand(access, chip, descriptor, descriptor.FanControlAutomaticValue);
                case AcpiEcFanControlWriteKind.DirectWordTarget:
                    return TryWriteDirectWordFanTarget(access, chip, descriptor, 0);
                case AcpiEcFanControlWriteKind.SmiPresetTarget:
                    return TryWriteSmiFanAutomatic(access, _options, descriptor);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Attempts to write embedded controller command.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteEmbeddedControllerCommand(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            int value)
        {
            if (!TryGetWriteExternalAccess(access, out var externalAccess))
            {
                return false;
            }

            return externalAccess.TryWriteEmbeddedControllerByte(
                chip,
                chip.Info.RawChipID,
                descriptor.FanControlManualRegister,
                0,
                AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand,
                (byte)MathEx.Clamp(value, 0, byte.MaxValue));
        }

        /// <summary>
        /// Attempts to write BIOS mailbox word fan target.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteBiosMailboxWordFanTarget(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            int value)
        {
            if (!TryGetWriteExternalAccess(access, out var externalAccess))
            {
                return false;
            }

            return TryWriteBiosMailboxWordFanTarget(externalAccess, descriptor.Index, value);
        }

        /// <summary>
        /// Attempts to write BIOS mailbox preset fan target.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWriteBiosMailboxPresetFanTarget(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            int value)
        {
            if (!TryGetWriteExternalAccess(access, out var externalAccess))
            {
                return false;
            }

            return TryWriteBiosMailboxPresetFanTarget(externalAccess, descriptor.Index, value);
        }

        /// <summary>
        /// Attempts to write SMI fan preset.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWriteSmiFanPreset(
            IMainboardChipAccess access,
            EmbeddedControllerFanControlOptions options,
            AcpiEcDescriptor descriptor,
            int value)
        {
            if (!AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess))
            {
                return false;
            }

            var preset   = MathEx.Clamp(value, 0, SmiFanPresetMaximum);
            var argument = (ushort)(descriptor.Index | (preset << 8));

            return smiAccess.TryWriteSmiCall(SmiFanControlCommand, argument);
        }

        /// <summary>
        /// Attempts to write SMI fan automatic.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWriteSmiFanAutomatic(
            IMainboardChipAccess access,
            EmbeddedControllerFanControlOptions options,
            AcpiEcDescriptor descriptor)
        {
            if (!AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess))
            {
                return false;
            }

            var argument = (ushort)(descriptor.Index | 0x0300);

            return smiAccess.TryWriteSmiCall(SmiFanControlCommand, argument);
        }

        /// <summary>
        /// Attempts to write direct word fan target.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWriteDirectWordFanTarget(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            int value)
        {
            if (descriptor.FanControlAutomaticRegister > byte.MaxValue || descriptor.FanControlManualRegister > byte.MaxValue)
            {
                return false;
            }

            var target = (ushort)MathEx.Clamp(value, 0, ushort.MaxValue);
            try
            {
                return access.TryWriteRegister(chip.Index, MainboardChipRegisterSpace.Runtime, (byte)descriptor.FanControlAutomaticRegister, (byte)(target >> 8  ), 0, MainboardChipRegisterAccessFlags.None, out _)
                    && access.TryWriteRegister(chip.Index, MainboardChipRegisterSpace.Runtime, (byte)descriptor.FanControlManualRegister   , (byte)(target & 0xFF), 0, MainboardChipRegisterAccessFlags.None, out _);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Processes scale byte to range for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="value">The value to use for scale byte to range.</param>
        /// <param name="maximum">The maximum used by the operation.</param>
        /// <returns>The value produced by scale byte to range.</returns>
        private static int ScaleByteToRange(byte value, int maximum)
        {
            if (maximum <= 0)
            {
                return 0;
            }

            return (int)Math.Round(value * maximum / 255.0);
        }

        /// <summary>
        /// Attempts to find fan control descriptor.
        /// </summary>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="descriptor">When this method returns, contains the descriptor result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryFindFanControlDescriptor(string channelID, out AcpiEcDescriptor descriptor)
        {
            descriptor = null;

            // Channel IDs contain enough descriptor identity to reconnect a persisted request with the active profile.
            foreach (var profile in s_profiles)
            {
                // Search the current profile's writable descriptors for the persisted channel identity.
                foreach (var candidate in profile.Descriptors)
                {
                    if (candidate.FanControlWriteKind != AcpiEcFanControlWriteKind.None
                     && string.Equals(CreateFanControlChannelID(candidate), channelID, StringComparison.Ordinal))
                    {
                        descriptor = candidate;

                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Creates fan control channel ID.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>A new fan control channel ID instance.</returns>
        private static string CreateFanControlChannelID(AcpiEcDescriptor descriptor)
        {
            return $"{FanControlChannelIDPrefix}.{descriptor.SensorID}.{descriptor.FanControlWriteKind}.{descriptor.FanControlManualRegister:X4}.{descriptor.FanControlAutomaticRegister:X4}.{descriptor.RequiredFanControlRawChipID:X8}";
        }

        /// <summary>
        /// Retrieves descriptor channel index.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>The requested descriptor channel index.</returns>
        private static int GetDescriptorChannelIndex(AcpiEcDescriptor descriptor)
        {
            var lastDot = descriptor.SensorID.LastIndexOf('.');

            if (lastDot < 0 || lastDot + 4 > descriptor.SensorID.Length)
            {
                return 0;
            }

            var suffix = descriptor.SensorID.Substring(lastDot + 1);

            if (suffix.StartsWith("FAN", StringComparison.OrdinalIgnoreCase)
             && int.TryParse(suffix.Substring(3), out var channel)
             && channel > 0)
            {
                return channel - 1;
            }

            return 0;
        }

        /// <summary>
        /// Attempts to get write external access.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="externalAccess">When this method returns, contains the external access result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryGetWriteExternalAccess(
            IMainboardChipAccess access,
            out IAcpiEmbeddedControllerExternalAccess externalAccess)
        {
            externalAccess = _options.ExternalAccess ?? access as IAcpiEmbeddedControllerExternalAccess;

            if (externalAccess == null && access is DriverMainboardChipAccess driverAccess)
            {
                externalAccess = new DriverHardwareAccess(driverAccess.Device);
            }

            return externalAccess != null;
        }

        /// <summary>
        /// Attempts to write BIOS mailbox word fan target.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWriteBiosMailboxWordFanTarget(IAcpiEmbeddedControllerExternalAccess externalAccess, byte fanIndex, int value)
        {
            var target = (ushort)MathEx.Clamp(value, 0, ushort.MaxValue);

            // Populate every mailbox argument before setting the execute byte. The firmware can begin consuming the
            // command immediately after that final status write.
            if (!AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady(externalAccess)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument0Register,
                    BiosMailboxSetFanCommand)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument1Register,
                    fanIndex)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument2Register,
                    BiosMailboxManualModeValue)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument3Register,
                    (byte)(target & 0xFF))
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument4Register,
                    (byte)(target >> 8))
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxStatusRegister,
                    BiosMailboxExecuteCommand)
               )
            {
                return false;
            }

            return AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady(externalAccess);
        }

        /// <summary>
        /// Attempts to write BIOS mailbox preset fan target.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWriteBiosMailboxPresetFanTarget(IAcpiEmbeddedControllerExternalAccess externalAccess, byte fanIndex, int value)
        {
            // This firmware accepts preset indices rather than arbitrary targets, so choose the closest supported step.
            var preset = FindClosestBiosMailboxPreset(value);

            if (!AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady(externalAccess)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument0Register,
                    BiosMailboxSetFanCommand)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument1Register,
                    fanIndex)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxArgument2Register,
                    preset)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(
                    externalAccess,
                    BiosMailboxStatusRegister,
                    BiosMailboxExecuteCommand)
               )
            {
                return false;
            }

            return AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady(externalAccess);
        }

        /// <summary>
        /// Processes find closest BIOS mailbox preset for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="value">The value to use for find closest BIOS mailbox preset.</param>
        /// <returns>The value produced by find closest BIOS mailbox preset.</returns>
        private static byte FindClosestBiosMailboxPreset(int value)
        {
            int closestIndex    = 0;
            var closestDistance = int.MaxValue;

            // Compare every BIOS preset with the requested target and retain the nearest supported level.
            for (int i = 0; i < s_biosMailboxPresetFanTargets.Length; ++i)
            {
                var distance = Math.Abs(s_biosMailboxPresetFanTargets[i] - value);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestIndex    = i;
                }
            }

            return (byte)closestIndex;
        }

        /// <summary>
        /// Creates SMI fan control profile.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="rawChipID">The raw chip identifier.</param>
        /// <returns>A new SMI fan control profile instance.</returns>
        private static EmbeddedControllerProfile<AcpiEcDescriptor> CreateSmiFanControlProfile(string name, uint rawChipID)
        {
            return RawChipProfile(
                name,
                rawChipID,
                SmiFanControl(Fan(0, "CPU Fan"         ), rawChipID),
                SmiFanControl(Fan(1, "Mainboard Fan"   ), rawChipID),
                SmiFanControl(Fan(2, "GPU Fan"         ), rawChipID),
                SmiFanControl(Fan(3, "Power Supply Fan"), rawChipID),
                SmiFanControl(Fan(4, "Chipset Fan"     ), rawChipID),
                SmiFanControl(Fan(5, "Memory Fan"      ), rawChipID),
                SmiFanControl(Fan(6, "PCI Fan"         ), rawChipID),
                SmiFanControl(Fan(7, "HDD Fan"         ), rawChipID));
        }

        /// <summary>
        /// Processes fan for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by fan.</returns>
        private static AcpiEcDescriptor Fan(int channelIndex, string name)
        {
            return new AcpiEcDescriptor(
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                (byte)channelIndex);
        }

        /// <summary>
        /// Processes BIOS mailbox word fan control for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="requiredRawChipID">The required raw chip ID used by the operation.</param>
        /// <returns>The value produced by BIOS mailbox word fan control.</returns>
        private static AcpiEcDescriptor BiosMailboxWordFanControl(AcpiEcDescriptor descriptor, uint requiredRawChipID)
        {
            return descriptor.WithFanControl(
                AcpiEcFanControlWriteKind.BiosMailboxWordTarget,
                BiosMailboxSetFanCommand,
                BiosMailboxStatusRegister,
                0,
                BiosMailboxMaximumFanTarget,
                false,
                requiredRawChipID);
        }

        /// <summary>
        /// Processes BIOS mailbox preset fan control for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="requiredRawChipID">The required raw chip ID used by the operation.</param>
        /// <returns>The value produced by BIOS mailbox preset fan control.</returns>
        private static AcpiEcDescriptor BiosMailboxPresetFanControl(AcpiEcDescriptor descriptor, uint requiredRawChipID)
        {
            return descriptor.WithFanControl(
                AcpiEcFanControlWriteKind.BiosMailboxPresetTarget,
                BiosMailboxSetFanCommand,
                BiosMailboxStatusRegister,
                0,
                BiosMailboxMaximumFanTarget,
                false,
                requiredRawChipID);
        }

        /// <summary>
        /// Processes SMI fan control for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="requiredRawChipID">The required raw chip identifier.</param>
        /// <returns>The value produced by SMI fan control.</returns>
        private static AcpiEcDescriptor SmiFanControl(AcpiEcDescriptor descriptor, uint requiredRawChipID)
        {
            return descriptor.WithFanControl(
                AcpiEcFanControlWriteKind.SmiPresetTarget,
                SmiFanControlCommand,
                SmiFanControlCommand,
                0,
                SmiFanPresetMaximum,
                false,
                requiredRawChipID);
        }

        /// <summary>
        /// Processes compal indexed command fan control for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="automaticValue">The automatic value used by the operation.</param>
        /// <param name="mirrorsOtherFanControls">The mirrors other fan controls used by the operation.</param>
        /// <param name="requiredRawChipID">The required raw chip ID used by the operation.</param>
        /// <returns>The value produced by compal indexed command fan control.</returns>
        private static AcpiEcDescriptor CompalIndexedCommandFanControl(
            AcpiEcDescriptor descriptor,
            byte command,
            byte automaticValue,
            bool mirrorsOtherFanControls,
            uint requiredRawChipID)
        {
            return descriptor.WithFanControl(
                AcpiEcFanControlWriteKind.EmbeddedControllerCommand,
                command,
                command,
                automaticValue,
                ManualDutyMaximumPercent,
                mirrorsOtherFanControls,
                requiredRawChipID);
        }

        /// <summary>
        /// Processes direct word fan control for the ACPI embedded controller fan control component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="highRegister">The high register used by the operation.</param>
        /// <param name="lowRegister">The low register used by the operation.</param>
        /// <param name="requiredRawChipID">The required raw chip ID used by the operation.</param>
        /// <returns>The value produced by direct word fan control.</returns>
        private static AcpiEcDescriptor DirectWordFanControl(AcpiEcDescriptor descriptor, byte highRegister, byte lowRegister, uint requiredRawChipID)
        {
            return descriptor.WithFanControl(
                AcpiEcFanControlWriteKind.DirectWordTarget,
                lowRegister,
                highRegister,
                0,
                DirectWordFanControlMaximumTarget,
                false,
                requiredRawChipID);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported ACPI EC fan control write kind values.
        /// </summary>
        enum AcpiEcFanControlWriteKind
        {
            /// <summary>
            /// Indicates that no ACPI EC fan control write kind option is selected.
            /// </summary>
            None,

            /// <summary>
            /// Identifies the embedded controller command ACPI EC fan control write kind option.
            /// </summary>
            EmbeddedControllerCommand,

            /// <summary>
            /// Identifies the direct word target ACPI EC fan control write kind option.
            /// </summary>
            DirectWordTarget,

            /// <summary>
            /// Identifies the BIOS mailbox word target ACPI EC fan control write kind option.
            /// </summary>
            BiosMailboxWordTarget,

            /// <summary>
            /// Identifies the BIOS mailbox preset target ACPI EC fan control write kind option.
            /// </summary>
            BiosMailboxPresetTarget,

            /// <summary>
            /// Identifies the SMI preset target ACPI EC fan control write kind option.
            /// </summary>
            SmiPresetTarget,
        }

        /// <summary>
        /// Provides the ACPI EC descriptor implementation used by the hardware monitoring system.
        /// </summary>
        sealed class AcpiEcDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AcpiEcDescriptor"/> class.
            /// </summary>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="index">The zero-based index of the target entry.</param>
            public AcpiEcDescriptor(string sensorID, string name, byte index)
                : this(sensorID, name, index, AcpiEcFanControlWriteKind.None, 0, 0, 0, 0, false, 0)
            {
            }

            /// <summary>
            /// Initializes a new instance of the <see cref="AcpiEcDescriptor"/> class.
            /// </summary>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <param name="fanControlWriteKind">The fan control write kind used by the operation.</param>
            /// <param name="fanControlManualRegister">The fan control manual register used by the operation.</param>
            /// <param name="fanControlAutomaticRegister">
            /// The fan control automatic register used by the operation.
            /// </param>
            /// <param name="fanControlAutomaticValue">The fan control automatic value used by the operation.</param>
            /// <param name="fanControlMaximumRawValue">The fan control maximum raw value used by the operation.</param>
            /// <param name="mirrorsOtherFanControls">The mirrors other fan controls used by the operation.</param>
            /// <param name="requiredFanControlRawChipID">
            /// The required fan control raw chip ID used by the operation.
            /// </param>
            AcpiEcDescriptor(
                string sensorID,
                string name,
                byte index,
                AcpiEcFanControlWriteKind fanControlWriteKind,
                ushort fanControlManualRegister,
                ushort fanControlAutomaticRegister,
                byte fanControlAutomaticValue,
                int fanControlMaximumRawValue,
                bool mirrorsOtherFanControls,
                uint requiredFanControlRawChipID)
            {
                SensorID                    = sensorID;
                Name                        = name;
                Index                       = index;
                FanControlWriteKind         = fanControlWriteKind;
                FanControlManualRegister    = fanControlManualRegister;
                FanControlAutomaticRegister = fanControlAutomaticRegister;
                FanControlAutomaticValue    = fanControlAutomaticValue;
                FanControlMaximumRawValue   = fanControlMaximumRawValue;
                MirrorsOtherFanControls     = mirrorsOtherFanControls;
                RequiredFanControlRawChipID = requiredFanControlRawChipID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the index.
            /// </summary>
            public byte Index { get; }

            /// <summary>
            /// Gets the fan control write kind.
            /// </summary>
            public AcpiEcFanControlWriteKind FanControlWriteKind { get; }

            /// <summary>
            /// Gets the fan control manual register.
            /// </summary>
            public ushort FanControlManualRegister { get; }

            /// <summary>
            /// Gets the fan control automatic register.
            /// </summary>
            public ushort FanControlAutomaticRegister { get; }

            /// <summary>
            /// Gets the fan control automatic value.
            /// </summary>
            public byte FanControlAutomaticValue { get; }

            /// <summary>
            /// Gets the fan control maximum raw value.
            /// </summary>
            public int FanControlMaximumRawValue { get; }

            /// <summary>
            /// Gets the mirrors other fan controls.
            /// </summary>
            public bool MirrorsOtherFanControls { get; }

            /// <summary>
            /// Gets the required fan control raw chip ID.
            /// </summary>
            public uint RequiredFanControlRawChipID { get; }

            #endregion

            #region Public

            /// <summary>
            /// Processes with fan control for the ACPI EC descriptor component.
            /// </summary>
            /// <param name="fanControlWriteKind">The fan control write kind used by the operation.</param>
            /// <param name="fanControlManualRegister">The fan control manual register used by the operation.</param>
            /// <param name="fanControlAutomaticRegister">
            /// The fan control automatic register used by the operation.
            /// </param>
            /// <param name="fanControlAutomaticValue">The fan control automatic value used by the operation.</param>
            /// <param name="fanControlMaximumRawValue">The fan control maximum raw value used by the operation.</param>
            /// <param name="mirrorsOtherFanControls">The mirrors other fan controls used by the operation.</param>
            /// <param name="requiredFanControlRawChipID">
            /// The required fan control raw chip ID used by the operation.
            /// </param>
            /// <returns>The value produced by with fan control.</returns>
            public AcpiEcDescriptor WithFanControl(
                AcpiEcFanControlWriteKind fanControlWriteKind,
                ushort fanControlManualRegister,
                ushort fanControlAutomaticRegister,
                byte fanControlAutomaticValue,
                int fanControlMaximumRawValue,
                bool mirrorsOtherFanControls,
                uint requiredFanControlRawChipID)
            {
                return new AcpiEcDescriptor(
                    SensorID,
                    Name,
                    Index,
                    fanControlWriteKind,
                    fanControlManualRegister,
                    fanControlAutomaticRegister,
                    fanControlAutomaticValue,
                    fanControlMaximumRawValue,
                    mirrorsOtherFanControls,
                    requiredFanControlRawChipID);
            }

            /// <summary>
            /// Determines whether fan control.
            /// </summary>
            /// <param name="rawChipID">The raw chip ID used by the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
            /// </returns>
            public bool SupportsFanControl(uint rawChipID)
            {
                return RequiredFanControlRawChipID == 0 || RequiredFanControlRawChipID == rawChipID;
            }

            #endregion
        }

        #endregion
    }
}
