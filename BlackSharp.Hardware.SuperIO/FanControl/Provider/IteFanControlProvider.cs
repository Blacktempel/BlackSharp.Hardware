// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Provider;
using System.Runtime.CompilerServices;
using MainboardFanControlModeProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlModeProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;

namespace BlackSharp.Hardware.SuperIO.FanControl.Provider
{
    /// <summary>
    /// Provides ITE fan control services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class IteFanControlProvider : IteSensorProvider, MainboardFanControlProvider, MainboardFanControlModeProvider
    {
        #region Fields

        /// <summary>
        /// Defines the bit mask used to extract ITE fan control manual mode mask.
        /// </summary>
        private const byte   IteFanControlManualModeMask    = 0x80;

        /// <summary>
        /// Defines the bit mask used to extract ITE fan control duty mask.
        /// </summary>
        private const byte   IteFanControlDutyMask          = 0x7F;

        /// <summary>
        /// Defines the fixed full ITE duty raw value value used by this component.
        /// </summary>
        private const byte   FullIteDutyRawValue            = IteFanControlDutyMask;

        /// <summary>
        /// Selects automatic SmartGuardian mode in an IT8720F PWM control register.
        /// </summary>
        private const byte   IT8720FAutomaticModeMask       = 0x80;

        /// <summary>
        /// Addresses the IT8720F register that selects SmartGuardian or on/off control for each PWM output.
        /// </summary>
        private const ushort IT8720FFanMainControlRegister  = 0x13;

        /// <summary>
        /// Addresses the IT8720F register containing each fan's on/off output state.
        /// </summary>
        private const ushort IT8720FFanControlRegister      = 0x14;

        /// <summary>
        /// Stores the automatic PWM control bytes captured when this provider sets manual duty.
        /// </summary>
        private readonly ConditionalWeakTable<IMainboardChipAccess, Dictionary<uint, byte?[]>> _it8720FAutomaticControlBytes = new();

        /// <summary>
        /// Gets the localized read-only write safety note.
        /// </summary>
        private static string ReadOnlyWriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesUnavailable);

        /// <summary>
        /// Gets the localized notice for validated fan-control writes.
        /// </summary>
        private static string ManualAutomaticWriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited);

        /// <summary>
        /// Stores the known supported fan control modes entries used by this component.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_supportedFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
            MainboardFanControlMode.AutomaticTemperature,
        };

        /// <summary>
        /// Lists the supported mode when no IT8720F automatic byte is available.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_manualFanControlMode =
        {
            MainboardFanControlMode.ManualDuty,
        };

        /// <summary>
        /// Stores the known primary fan descriptors entries used by this component.
        /// </summary>
        private static readonly IteFanDescriptor[] s_primaryFanDescriptors =
        {
            new("Fan #1", 0x0D, 0x18, "ITE.FAN1"),
            new("Fan #2", 0x0E, 0x19, "ITE.FAN2"),
            new("Fan #3", 0x0F, 0x1A, "ITE.FAN3"),
        };

        /// <summary>
        /// Stores the known extended fan descriptors entries used by this component.
        /// </summary>
        private static readonly IteFanDescriptor[] s_extendedFanDescriptors =
        {
            new("Fan #1", 0x0D, 0x18, "ITE.FAN1"),
            new("Fan #2", 0x0E, 0x19, "ITE.FAN2"),
            new("Fan #3", 0x0F, 0x1A, "ITE.FAN3"),
            new("Fan #4", 0x80, 0x81, "ITE.FAN4"),
            new("Fan #5", 0x82, 0x83, "ITE.FAN5"),
            new("Fan #6", 0x4C, 0x4D, "ITE.FAN6"),
        };

        /// <summary>
        /// Stores the known primary fan control descriptors entries used by this component.
        /// </summary>
        private static readonly IteFanControlDescriptor[] s_primaryFanControlDescriptors =
        {
            new(0, "ITE.PWM1", "ITE.FAN1", "PWM #1", 0x15),
            new(1, "ITE.PWM2", "ITE.FAN2", "PWM #2", 0x16),
            new(2, "ITE.PWM3", "ITE.FAN3", "PWM #3", 0x17),
        };

        /// <summary>
        /// Stores the known extended fan control descriptors entries used by this component.
        /// </summary>
        private static readonly IteFanControlDescriptor[] s_extendedFanControlDescriptors =
        {
            new(0, "ITE.PWM1", "ITE.FAN1", "PWM #1", 0x15),
            new(1, "ITE.PWM2", "ITE.FAN2", "PWM #2", 0x16),
            new(2, "ITE.PWM3", "ITE.FAN3", "PWM #3", 0x17),
            new(3, "ITE.PWM4", "ITE.FAN4", "PWM #4", 0x7F),
            new(4, "ITE.PWM5", "ITE.FAN5", "PWM #5", 0xA7),
            new(5, "ITE.PWM6", "ITE.FAN6", "PWM #6", 0xAF),
        };

        #endregion

        #region Public

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var controls = new List<MainboardFanControlChannel>();

            var profile             = GetIteFanProfile(chip.Identity.Chip);
            var canWriteFanControls = profile.CanWriteFanControls;

            var usesIT8720FPwm = chip.Identity.Chip == MainboardChipModel.IteIT8720F;
            var routing        = usesIT8720FPwm ? ReadIT8720FFanRouting(access, chip.Index) : default;

            // Build each ITE fan-control channel from its board-profile registers and current mode.
            foreach (var descriptor in profile.FanControlDescriptors)
            {
                byte? raw = null;

                try
                {
                    raw = ReadRuntimeRegister(access, chip.Index, descriptor.PwmRegister);
                }
                catch
                {
                    // Keep the channel visible without a PWM register value.
                }

                var mode = DecodeFanControlMode(usesIT8720FPwm, routing, descriptor.ChannelIndex, raw, out var duty, out var registerDuty);

                var canSetManualDuty = canWriteFanControls && (!usesIT8720FPwm
                                    || raw.HasValue && IsIT8720FPwmEnabled(routing.MainControl, descriptor.ChannelIndex));

                var canSetAutomaticMode = canSetManualDuty && (!usesIT8720FPwm
                                        || mode == MainboardFanControlMode.AutomaticTemperature
                                        || HasIT8720FAutomaticControlByte(access, chip.Index, descriptor.ChannelIndex));

                var supportedModes = profile.SupportedModes;

                if (!canSetManualDuty)
                {
                    supportedModes = Array.Empty<MainboardFanControlMode>();
                }
                else if (!canSetAutomaticMode)
                {
                    supportedModes = s_manualFanControlMode;
                }

                controls.Add(new MainboardFanControlChannel
                {
                    ChipIndex           = chip.Index,
                    Vendor              = chip.Identity.Vendor,
                    Chip                = chip.Identity.Chip,
                    VendorName          = chip.Identity.VendorName,
                    ChipName            = chip.Identity.ChipName,
                    ChannelID           = descriptor.ChannelID,
                    SensorID            = descriptor.SensorID,
                    Name                = descriptor.Name,
                    ControlFamily       = profile.Name,
                    WriteSafetyNote     = canSetManualDuty ? profile.WriteSafetyNote : ReadOnlyWriteSafetyNote,
                    ChannelIndex        = descriptor.ChannelIndex,
                    CurrentDutyRegister = descriptor.PwmRegister,
                    ManualDutyRegister  = descriptor.PwmRegister,
                    ModeRegister        = descriptor.PwmRegister,
                    CurrentDutyRaw      = duty,
                    CurrentDutyPercent  = duty.HasValue ? duty.Value * 100.0 / FullIteDutyRawValue : null,
                    CurrentMode         = mode,
                    SupportedModes      = supportedModes,
                    Registers           = CreateFanControlRegisters(descriptor, raw, mode, registerDuty, canSetManualDuty),
                    IsWriteRestricted   = !canSetManualDuty,
                    CanSetManualDuty    = canSetManualDuty,
                    CanSetAutomaticMode = canSetAutomaticMode,
                });
            }

            return controls;
        }

        /// <summary>
        /// Attempts to refresh mutable fan-control state in previously discovered channels.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="controls">The previously discovered controls to update.</param>
        /// <param name="allowWrites">Whether fan-control writes are enabled by the backend.</param>
        /// <returns><see langword="true"/> when every control was matched and refreshed; otherwise, <see langword="false"/>.</returns>
        internal bool TryRefreshFanControlStates(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardFanControlChannel> controls,
            bool allowWrites)
        {
            var profile = GetIteFanProfile(chip.Identity.Chip);

            var usesIT8720FPwm = chip.Identity.Chip == MainboardChipModel.IteIT8720F;
            var routing       = usesIT8720FPwm ? ReadIT8720FFanRouting(access, chip.Index) : default;

            int matchedCount = 0;

            // Match each existing channel to its PWM register and update the live mode and duty.
            foreach (var control in controls)
            {
                IteFanControlDescriptor descriptor = default;
                bool matched = false;

                // Find the descriptor for this channel's stable identifier.
                foreach (var candidate in profile.FanControlDescriptors)
                {
                    if (StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, control.ChannelID))
                    {
                        descriptor = candidate;
                        matched    = true;

                        break;
                    }
                }

                if (!matched)
                {
                    continue;
                }

                ++matchedCount;

                byte? raw = null;

                try
                {
                    raw = ReadRuntimeRegister(access, chip.Index, descriptor.PwmRegister);
                }
                catch
                {
                    // Keep the cached channel and expose an unavailable live value until the next refresh succeeds.
                }

                // Request full enumeration if a read-only channel now has a readable, routed PWM register.
                if (usesIT8720FPwm && allowWrites && !control.CanSetManualDuty && raw.HasValue
                 && IsIT8720FPwmEnabled(routing.MainControl, descriptor.ChannelIndex))
                {
                    return false;
                }

                var mode = DecodeFanControlMode(usesIT8720FPwm, routing, descriptor.ChannelIndex, raw, out var duty, out var registerDuty);

                control.CurrentDutyRaw     = duty;
                control.CurrentDutyPercent = duty.HasValue ? duty.Value * 100.0 / FullIteDutyRawValue : null;
                control.CurrentMode        = mode;

                // An automatic register value makes automatic mode available on an already writable channel.
                if (usesIT8720FPwm && control.CanSetManualDuty && !control.IsWriteRestricted && !control.CanSetAutomaticMode
                 && mode == MainboardFanControlMode.AutomaticTemperature)
                {
                    control.CanSetAutomaticMode = true;
                    control.SupportedModes      = s_supportedFanControlModes;
                }

                // Only refresh the descriptor's PWM register report entry.
                foreach (var register in control.Registers)
                {
                    if (register.Register != descriptor.PwmRegister)
                    {
                        continue;
                    }

                    register.RawValue     = raw;
                    register.ValuePercent = registerDuty.HasValue ? registerDuty.Value * 100.0 / FullIteDutyRawValue : null;
                    register.ValueName    = mode != MainboardFanControlMode.Unknown ? mode.ToString() : string.Empty;
                }
            }

            return matchedCount == controls.Count;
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
            if (!TryGetWritableFanControlDescriptor(chip.Identity.Chip, channelID, out var descriptor))
            {
                return false;
            }

            try
            {
                var rawDuty = (byte)Math.Round(duty * FullIteDutyRawValue / 255.0);

                rawDuty = (byte)(rawDuty & IteFanControlDutyMask);

                if (chip.Identity.Chip == MainboardChipModel.IteIT8720F)
                {
                    return TrySetIT8720FPwm(access, chip.Index, descriptor, MainboardFanControlMode.ManualDuty, rawDuty);
                }

                return WriteRuntimeRegister(access, chip.Index, descriptor.PwmRegister, (byte)(rawDuty | IteFanControlManualModeMask));
            }
            catch
            {
                return false;
            }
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
            if (!TryGetWritableFanControlDescriptor(chip.Identity.Chip, channelID, out var descriptor))
            {
                return false;
            }

            try
            {
                if (chip.Identity.Chip == MainboardChipModel.IteIT8720F)
                {
                    return TrySetIT8720FPwm(access, chip.Index, descriptor, MainboardFanControlMode.AutomaticTemperature);
                }

                var raw = ReadRuntimeRegister(access, chip.Index, descriptor.PwmRegister);

                if (!raw.HasValue)
                {
                    return false;
                }

                return WriteRuntimeRegister(access, chip.Index, descriptor.PwmRegister, (byte)(raw.Value & IteFanControlDutyMask));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlMode(IMainboardChipAccess access, MainboardChipDevice chip, string channelID, MainboardFanControlMode mode)
        {
            if (!TryGetWritableFanControlDescriptor(chip.Identity.Chip, channelID, out var descriptor)
             || !mode.Any(s_supportedFanControlModes))
            {
                return false;
            }

            try
            {
                if (chip.Identity.Chip == MainboardChipModel.IteIT8720F)
                {
                    return TrySetIT8720FPwm(access, chip.Index, descriptor, mode);
                }

                // Preserve the current duty bits while changing only the register's manual-mode flag.
                var raw  = ReadRuntimeRegister(access, chip.Index, descriptor.PwmRegister);

                if (!raw.HasValue)
                {
                    return false;
                }

                var duty = (byte)(raw.Value & IteFanControlDutyMask);

                if (mode == MainboardFanControlMode.ManualDuty)
                {
                    duty |= IteFanControlManualModeMask;
                }

                return WriteRuntimeRegister(access, chip.Index, descriptor.PwmRegister, duty);
            }
            catch
            {
                // Register access can disappear during suspend or device removal; report an unsuccessful write.
                return false;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Restores the IT8720F PWM byte captured in the channel's initial state.
        /// </summary>
        /// <param name="access">The register access used to restore the PWM setting.</param>
        /// <param name="chip">The IT8720F chip whose channel is restored.</param>
        /// <param name="initialState">The original channel state and its PWM register byte.</param>
        /// <returns><see langword="true"/> when the original PWM byte was written.</returns>
        internal bool TryRestoreIT8720FFanControl(IMainboardChipAccess access, MainboardChipDevice chip, MainboardFanControlChannel initialState)
        {
            if (chip.Identity.Chip != MainboardChipModel.IteIT8720F
             || initialState.IsWriteRestricted
             || !TryGetWritableFanControlDescriptor(chip.Identity.Chip, initialState.ChannelID, out var descriptor))
            {
                return false;
            }

            var raw = initialState.Registers.FirstOrDefault(register => register.Register == descriptor.PwmRegister)?.RawValue;

            if (!raw.HasValue)
            {
                return false;
            }

            var controlBytes = _it8720FAutomaticControlBytes.GetOrCreateValue(access);

            lock (controlBytes)
            {
                try
                {
                    return IsIT8720FPwmEnabled(ReadRuntimeRegister(access, chip.Index, IT8720FFanMainControlRegister), descriptor.ChannelIndex)
                        && WriteRuntimeRegister(access, chip.Index, descriptor.PwmRegister, raw.Value);
                }
                catch
                {
                    return false;
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads the two IT8720F registers that select PWM routing and on/off state.
        /// </summary>
        /// <param name="access">The access used to read the runtime registers.</param>
        /// <param name="chipIndex">The index of the IT8720F chip.</param>
        /// <returns>The shared routing bytes, or null components when the registers cannot be read.</returns>
        private static IT8720FFanRouting ReadIT8720FFanRouting(IMainboardChipAccess access, uint chipIndex)
        {
            try
            {
                return new IT8720FFanRouting(
                    ReadRuntimeRegister(access, chipIndex, IT8720FFanMainControlRegister),
                    ReadRuntimeRegister(access, chipIndex, IT8720FFanControlRegister));
            }
            catch
            {
                return default;
            }
        }

        /// <summary>
        /// Checks whether an IT8720F channel is routed through SmartGuardian.
        /// </summary>
        /// <param name="mainControl">The IT8720F fan main control byte.</param>
        /// <param name="channelIndex">The zero-based PWM channel index.</param>
        /// <returns>Whether the channel's SmartGuardian enable bit is set.</returns>
        private static bool IsIT8720FPwmEnabled(byte? mainControl, int channelIndex)
        {
            return mainControl.HasValue && (mainControl.Value & (1 << channelIndex)) != 0;
        }

        /// <summary>
        /// Decodes the mode, output duty and duty encoded in the PWM register.
        /// </summary>
        /// <param name="usesIT8720FPwm">Whether to use the IT8720F routing and mode layout.</param>
        /// <param name="routing">The IT8720F routing and output control bytes.</param>
        /// <param name="channelIndex">The zero-based PWM channel index.</param>
        /// <param name="raw">The PWM register byte, if available.</param>
        /// <param name="duty">The available output duty in seven-bit units, or null when unknown.</param>
        /// <param name="registerDuty">The duty encoded in the PWM register, or null when it does not encode duty.</param>
        /// <returns>The current channel mode.</returns>
        private static MainboardFanControlMode DecodeFanControlMode(
            bool usesIT8720FPwm, IT8720FFanRouting routing, int channelIndex, byte? raw, out byte? duty, out byte? registerDuty)
        {
            duty         = null;
            registerDuty = null;

            if (!usesIT8720FPwm)
            {
                duty         = raw.HasValue ? (byte?)(raw.Value & IteFanControlDutyMask) : null;
                registerDuty = duty;

                return raw.HasValue ? DecodeIteFanControlMode(raw.Value) : MainboardFanControlMode.Unknown;
            }

            if (!routing.MainControl.HasValue)
            {
                return MainboardFanControlMode.Unknown;
            }

            if (!IsIT8720FPwmEnabled(routing.MainControl, channelIndex))
            {
                if (!routing.OutputControl.HasValue)
                {
                    return MainboardFanControlMode.Unknown;
                }

                // The on/off output bypasses the PWM register entirely.
                if ((routing.OutputControl.Value & (1 << channelIndex)) != 0)
                {
                    duty = FullIteDutyRawValue;

                    return MainboardFanControlMode.ManualDuty;
                }

                duty = 0;

                return MainboardFanControlMode.Off;
            }

            if (!raw.HasValue)
            {
                return MainboardFanControlMode.Unknown;
            }

            // In automatic mode the low bits select a temperature source, not the fan duty.
            if ((raw.Value & IT8720FAutomaticModeMask) != 0)
            {
                return MainboardFanControlMode.AutomaticTemperature;
            }

            duty         = (byte)(raw.Value & IteFanControlDutyMask);
            registerDuty = duty;

            return MainboardFanControlMode.ManualDuty;
        }

        /// <summary>
        /// Checks for an automatic PWM control byte captured from the specified channel.
        /// </summary>
        /// <param name="access">The register access for this chip.</param>
        /// <param name="chipIndex">The index of the IT8720F chip.</param>
        /// <param name="channelIndex">The zero-based PWM channel index.</param>
        /// <returns>Whether a hardware-provided automatic byte is available to restore.</returns>
        private bool HasIT8720FAutomaticControlByte(IMainboardChipAccess access, uint chipIndex, int channelIndex)
        {
            if (!_it8720FAutomaticControlBytes.TryGetValue(access, out var controlBytes))
            {
                return false;
            }

            lock (controlBytes)
            {
                return controlBytes.TryGetValue(chipIndex, out var channels) && channels[channelIndex].HasValue;
            }
        }

        /// <summary>
        /// Sets manual duty or restores a captured automatic setting on a SmartGuardian-enabled channel.
        /// </summary>
        /// <param name="access">The access used to read and write runtime registers.</param>
        /// <param name="chipIndex">The index of the IT8720F chip.</param>
        /// <param name="descriptor">Identifies the PWM channel and register.</param>
        /// <param name="mode">The requested manual or automatic mode.</param>
        /// <param name="manualDuty">The requested seven-bit manual duty, or null to select manual mode alone.</param>
        /// <returns>Whether the PWM byte already matches the request or was written.</returns>
        private bool TrySetIT8720FPwm(IMainboardChipAccess access, uint chipIndex, IteFanControlDescriptor descriptor,
            MainboardFanControlMode mode, byte? manualDuty = null)
        {
            var controlBytes = _it8720FAutomaticControlBytes.GetOrCreateValue(access);

            lock (controlBytes)
            {
                if (!IsIT8720FPwmEnabled(ReadRuntimeRegister(access, chipIndex, IT8720FFanMainControlRegister), descriptor.ChannelIndex))
                {
                    return false;
                }

                var raw = ReadRuntimeRegister(access, chipIndex, descriptor.PwmRegister);

                if (!raw.HasValue)
                {
                    return false;
                }

                var automatic = (raw.Value & IT8720FAutomaticModeMask) != 0;

                if (mode == MainboardFanControlMode.AutomaticTemperature)
                {
                    if (automatic)
                    {
                        return true;
                    }

                    var savedAutomatic = controlBytes.TryGetValue(chipIndex, out var channels) ? channels[descriptor.ChannelIndex] : null;

                    return savedAutomatic.HasValue && WriteRuntimeRegister(access, chipIndex, descriptor.PwmRegister, savedAutomatic.Value);
                }

                if (automatic)
                {
                    if (!controlBytes.TryGetValue(chipIndex, out var channels))
                    {
                        channels = new byte?[s_primaryFanControlDescriptors.Length];
                        controlBytes.Add(chipIndex, channels);
                    }

                    channels[descriptor.ChannelIndex] = raw.Value;
                }

                // With no requested duty, preserve existing manual duty or select full speed if leaving automatic mode.
                var requested = manualDuty ?? (automatic ? FullIteDutyRawValue : raw.Value);

                return raw.Value == requested || WriteRuntimeRegister(access, chipIndex, descriptor.PwmRegister, requested);
            }
        }

        /// <summary>
        /// Creates fan control registers.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="mode">The mode of the PWM output.</param>
        /// <param name="registerDuty">The manual duty encoded in the PWM register, if it contains duty.</param>
        /// <param name="canWriteFanControls">The can write fan controls used by the operation.</param>
        /// <returns>The newly created fan control registers entries.</returns>
        private static IReadOnlyList<MainboardFanControlRegister> CreateFanControlRegisters(
            IteFanControlDescriptor descriptor,
            byte? raw,
            MainboardFanControlMode mode,
            byte? registerDuty,
            bool canWriteFanControls)
        {
            return new[]
            {
                new MainboardFanControlRegister
                {
                    Name         = "PWM duty and mode",
                    ValueName    = mode != MainboardFanControlMode.Unknown ? mode.ToString() : string.Empty,
                    Register     = descriptor.PwmRegister,
                    RawValue     = raw,
                    ValuePercent = registerDuty.HasValue
                        ? registerDuty.Value * 100.0 / FullIteDutyRawValue
                        : null,
                    CanWrite     = canWriteFanControls,
                },
            };
        }

        /// <summary>
        /// Processes decode ITE fan control mode for the ITE fan control component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode ITE fan control mode.</returns>
        private static MainboardFanControlMode DecodeIteFanControlMode(byte raw)
        {
            return (raw & IteFanControlManualModeMask) != 0
                 ? MainboardFanControlMode.ManualDuty
                 : MainboardFanControlMode.AutomaticTemperature;
        }

        /// <summary>
        /// Retrieves ITE fan profile.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested ITE fan profile.</returns>
        private static IteFanProfile GetIteFanProfile(MainboardChipModel chip)
        {
            // Chip capabilities choose both the readable tachometer set and the safe writable control descriptors.
            var hasExtendedFanTachometers = SupportsIteExtendedFanChannels(chip);
            var hasExtendedFanControls    = SupportsIteExtendedFanChannels(chip);
            var canWriteFanControls       = SupportsIteFanControlWrites(chip);
            var supportedModes            = canWriteFanControls ? s_supportedFanControlModes : Array.Empty<MainboardFanControlMode>();
            var writeSafetyNote           = canWriteFanControls ? ManualAutomaticWriteSafetyNote : ReadOnlyWriteSafetyNote;

            if (hasExtendedFanControls)
            {
                // Extended families retain primary sensors but expose a larger control-register bank.
                var family = GetIteExtendedFanControlFamily(chip, canWriteFanControls);

                return new IteFanProfile(
                    family,
                    hasExtendedFanTachometers ? s_extendedFanDescriptors : s_primaryFanDescriptors,
                    s_extendedFanControlDescriptors,
                    canWriteFanControls,
                    supportedModes,
                    writeSafetyNote);
            }

            return new IteFanProfile(
                GetItePrimaryFanControlFamily(chip, canWriteFanControls),
                hasExtendedFanTachometers ? s_extendedFanDescriptors : s_primaryFanDescriptors,
                s_primaryFanControlDescriptors,
                canWriteFanControls,
                supportedModes,
                writeSafetyNote);
        }

        /// <summary>
        /// Retrieves ITE primary fan control family.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="canWriteFanControls">The can write fan controls used by the operation.</param>
        /// <returns>The requested ITE primary fan control family.</returns>
        private static string GetItePrimaryFanControlFamily(MainboardChipModel chip, bool canWriteFanControls)
        {
            if (IsIte87xxFanControlChip(chip))
            {
                return canWriteFanControls ? "ITE IT87xx 3-channel PWM" : "ITE IT87xx 3-channel PWM readback";
            }

            return canWriteFanControls ? "ITE primary 3-channel PWM" : "ITE primary 3-channel PWM readback";
        }

        /// <summary>
        /// Retrieves ITE extended fan control family.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="canWriteFanControls">The can write fan controls used by the operation.</param>
        /// <returns>The requested ITE extended fan control family.</returns>
        private static string GetIteExtendedFanControlFamily(MainboardChipModel chip, bool canWriteFanControls)
        {
            if (IsIte86xxFanControlChip(chip))
            {
                return canWriteFanControls ? "ITE IT86xx 6-channel PWM" : "ITE IT86xx 6-channel PWM readback";
            }

            if (IsIte879xFanControlChip(chip))
            {
                return canWriteFanControls ? "ITE IT879x 6-channel PWM" : "ITE IT879x 6-channel PWM readback";
            }

            return canWriteFanControls ? "ITE modern 6-channel PWM" : "ITE modern 6-channel PWM readback";
        }

        /// <summary>
        /// Attempts to get writable fan control descriptor.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="descriptor">When this method returns, contains the descriptor result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetWritableFanControlDescriptor(MainboardChipModel chip, string channelID, out IteFanControlDescriptor descriptor)
        {
            var profile = GetIteFanProfile(chip);

            if (!profile.CanWriteFanControls)
            {
                descriptor = default;

                return false;
            }

            foreach (var candidate in profile.FanControlDescriptors)
            {
                if (StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, channelID))
                {
                    descriptor = candidate;

                    return true;
                }
            }

            descriptor = default;

            return false;
        }

        /// <summary>
        /// Determines whether ITE8X fan control chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIte86xxFanControlChip(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT8603F:
                case MainboardChipModel.IteIT8606E:
                case MainboardChipModel.IteIT8607E:
                case MainboardChipModel.IteIT8613E:
                case MainboardChipModel.IteIT8617F:
                case MainboardChipModel.IteIT8620E:
                case MainboardChipModel.IteIT8622E:
                case MainboardChipModel.IteIT8623E:
                case MainboardChipModel.IteIT8625E:
                case MainboardChipModel.IteIT8626E:
                case MainboardChipModel.IteIT8628E:
                case MainboardChipModel.IteIT8631E:
                case MainboardChipModel.IteIT8632E:
                case MainboardChipModel.IteIT8637E:
                case MainboardChipModel.IteIT8638F:
                case MainboardChipModel.IteIT8655E:
                case MainboardChipModel.IteIT8661E:
                case MainboardChipModel.IteIT8665E:
                case MainboardChipModel.IteIT8686E:
                case MainboardChipModel.IteIT8688E:
                case MainboardChipModel.IteIT8689E:
                case MainboardChipModel.IteIT8696E:
                case MainboardChipModel.IteIT8698E:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Determines whether ITE87 fan control chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIte879xFanControlChip(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT87952EIT87953E:
                case MainboardChipModel.IteIT8790E:
                case MainboardChipModel.IteIT8791E:
                case MainboardChipModel.IteIT8792E:
                case MainboardChipModel.IteIT8795E:
                case MainboardChipModel.IteIT8799F:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Determines whether ITE8X fan control chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIte87xxFanControlChip(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT8702F:
                case MainboardChipModel.IteIT8705:
                case MainboardChipModel.IteIT8706R:
                case MainboardChipModel.IteIT8708F:
                case MainboardChipModel.IteIT8710F:
                case MainboardChipModel.IteIT8711F:
                case MainboardChipModel.IteIT8712F:
                case MainboardChipModel.IteIT8716F:
                case MainboardChipModel.IteIT8718F:
                case MainboardChipModel.IteIT8720F:
                case MainboardChipModel.IteIT8721F:
                case MainboardChipModel.IteIT8722F:
                case MainboardChipModel.IteIT8726F:
                case MainboardChipModel.IteIT8728F:
                case MainboardChipModel.IteIT8731F:
                case MainboardChipModel.IteIT8732F:
                case MainboardChipModel.IteIT8733F:
                case MainboardChipModel.IteIT8736:
                case MainboardChipModel.IteIT8738F:
                case MainboardChipModel.IteIT8739F:
                case MainboardChipModel.IteIT8761E:
                case MainboardChipModel.IteIT8771F:
                case MainboardChipModel.IteIT8772F:
                case MainboardChipModel.IteIT8781F:
                case MainboardChipModel.IteIT8782F:
                case MainboardChipModel.IteIT8783F:
                case MainboardChipModel.IteIT8785F:
                case MainboardChipModel.IteIT8786F:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Determines whether ITE fan control writes.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsIteFanControlWrites(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT8603F:
                case MainboardChipModel.IteIT8606E:
                case MainboardChipModel.IteIT8607E:
                case MainboardChipModel.IteIT8613E:
                case MainboardChipModel.IteIT8617F:
                case MainboardChipModel.IteIT8620E:
                case MainboardChipModel.IteIT8622E:
                case MainboardChipModel.IteIT8623E:
                case MainboardChipModel.IteIT8625E:
                case MainboardChipModel.IteIT8626E:
                case MainboardChipModel.IteIT8628E:
                case MainboardChipModel.IteIT8631E:
                case MainboardChipModel.IteIT8632E:
                case MainboardChipModel.IteIT8637E:
                case MainboardChipModel.IteIT8638F:
                case MainboardChipModel.IteIT8655E:
                case MainboardChipModel.IteIT8661E:
                case MainboardChipModel.IteIT8665E:
                case MainboardChipModel.IteIT8686E:
                case MainboardChipModel.IteIT8688E:
                case MainboardChipModel.IteIT8689E:
                case MainboardChipModel.IteIT8696E:
                case MainboardChipModel.IteIT8698E:
                case MainboardChipModel.IteIT8720F:
                case MainboardChipModel.IteIT87952EIT87953E:
                case MainboardChipModel.IteIT8790E:
                case MainboardChipModel.IteIT8791E:
                case MainboardChipModel.IteIT8792E:
                case MainboardChipModel.IteIT8795E:
                case MainboardChipModel.IteIT8799F:
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Holds the IT8720F SmartGuardian routing and on/off output registers.
        /// </summary>
        private readonly struct IT8720FFanRouting
        {
            #region Constructor

            /// <summary>
            /// Initializes the register snapshot.
            /// </summary>
            /// <param name="mainControl">The SmartGuardian routing byte, if available.</param>
            /// <param name="outputControl">The output state byte, if available.</param>
            public IT8720FFanRouting(byte? mainControl, byte? outputControl)
            {
                MainControl   = mainControl;
                OutputControl = outputControl;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the SmartGuardian enable bits by channel, or null if the register was unreadable.
            /// </summary>
            public byte? MainControl { get; }

            /// <summary>
            /// Gets the on/off output bits by channel, or null if the register was unreadable.
            /// </summary>
            public byte? OutputControl { get; }

            #endregion
        }

        /// <summary>
        /// Represents ITE fan profile data.
        /// </summary>
        readonly struct IteFanProfile
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="IteFanProfile"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="fanDescriptors">The fan descriptors used by the operation.</param>
            /// <param name="fanControlDescriptors">The fan control descriptors used by the operation.</param>
            /// <param name="canWriteFanControls">The can write fan controls used by the operation.</param>
            /// <param name="supportedModes">The supported modes used by the operation.</param>
            /// <param name="writeSafetyNote">The write safety note used by the operation.</param>
            public IteFanProfile(
                string name,
                IReadOnlyList<IteFanDescriptor> fanDescriptors,
                IReadOnlyList<IteFanControlDescriptor> fanControlDescriptors,
                bool canWriteFanControls,
                IReadOnlyList<MainboardFanControlMode> supportedModes,
                string writeSafetyNote)
            {
                Name                  = name;
                FanDescriptors        = fanDescriptors;
                FanControlDescriptors = fanControlDescriptors;
                CanWriteFanControls   = canWriteFanControls;
                SupportedModes        = supportedModes;
                WriteSafetyNote       = writeSafetyNote;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the fan descriptors associated with this instance.
            /// </summary>
            public IReadOnlyList<IteFanDescriptor> FanDescriptors { get; }

            /// <summary>
            /// Gets the fan control descriptors associated with this instance.
            /// </summary>
            public IReadOnlyList<IteFanControlDescriptor> FanControlDescriptors { get; }

            /// <summary>
            /// Gets a value indicating whether write fan controls can be performed.
            /// </summary>
            public bool CanWriteFanControls { get; }

            /// <summary>
            /// Gets the supported modes associated with this instance.
            /// </summary>
            public IReadOnlyList<MainboardFanControlMode> SupportedModes { get; }

            /// <summary>
            /// Gets the write safety note.
            /// </summary>
            public string WriteSafetyNote { get; }

            #endregion
        }

        /// <summary>
        /// Represents ITE fan control descriptor data.
        /// </summary>
        readonly struct IteFanControlDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="IteFanControlDescriptor"/> class.
            /// </summary>
            /// <param name="channelIndex">The channel index used by the operation.</param>
            /// <param name="channelID">The channel identifier.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="pwmRegister">The PWM register used by the operation.</param>
            public IteFanControlDescriptor(int channelIndex, string channelID, string sensorID, string name, ushort pwmRegister)
            {
                ChannelIndex = channelIndex;
                ChannelID    = channelID;
                SensorID     = sensorID;
                Name         = name;
                PwmRegister  = pwmRegister;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the channel index.
            /// </summary>
            public int ChannelIndex { get; }

            /// <summary>
            /// Gets the channel identifier.
            /// </summary>
            public string ChannelID { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the PWM register.
            /// </summary>
            public ushort PwmRegister { get; }

            #endregion
        }

        /// <summary>
        /// Represents ITE fan descriptor data.
        /// </summary>
        readonly struct IteFanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="IteFanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="lowRegister">The low register used by the operation.</param>
            /// <param name="highRegister">The high register used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public IteFanDescriptor(string name, ushort lowRegister, ushort highRegister, string sensorID)
            {
                Name         = name;
                LowRegister  = lowRegister;
                HighRegister = highRegister;
                SensorID     = sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the low register.
            /// </summary>
            public ushort LowRegister { get; }

            /// <summary>
            /// Gets the high register.
            /// </summary>
            public ushort HighRegister { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        #endregion
    }
}
