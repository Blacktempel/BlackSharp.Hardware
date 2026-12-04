// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Provider;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.SuperIO.Provider.SuperIOHardwareProvider>;
using MainboardFanControlModeProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlModeProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;

namespace BlackSharp.Hardware.SuperIO.FanControl.Provider
{
    /// <summary>
    /// Provides Fintek fan control services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class FintekFanControlProvider :
        FintekSensorProvider,
        MainboardFanControlProvider,
        MainboardFanControlModeProvider
    {
        #region Fields

        /// <summary>
        /// Defines the fixed basic fan control family value used by this component.
        /// </summary>
        private const string BasicFanControlFamily     = "Fintek basic PWM";

        /// <summary>
        /// Defines the fixed extended fan control family value used by this component.
        /// </summary>
        private const string ExtendedFanControlFamily  = "Fintek extended PWM";

        /// <summary>
        /// Selects duty-cycle and manual control with two bits per fan on the F71882FG register map.
        /// </summary>
        private const byte FanPWMEnableRegister = 0x96;

        /// <summary>
        /// Selects the fan register bank on the affected Fintek chips.
        /// </summary>
        private const byte FanFaultTRegister = 0x9F;

        /// <summary>
        /// Selects the alternate fan register bank when set.
        /// </summary>
        private const byte FanProgramSelectMask = 0x80;

        /// <summary>
        /// Gets the localized read-only write safety note.
        /// </summary>
        private static string ReadOnlyWriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesUnavailable);

        /// <summary>
        /// Gets the localized notice for validated fan-control writes.
        /// </summary>
        private static string ManualOnlyWriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited);

        /// <summary>
        /// Stores the known manual duty fan control modes entries used by this component.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_manualDutyFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
        };

        /// <summary>
        /// Exposes the manual override and the two original automatic control modes.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_restorableFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
            MainboardFanControlMode.AutomaticTemperature,
            MainboardFanControlMode.AutomaticSpeed,
        };

        /// <summary>
        /// Synchronizes multi-register mode changes and their saved original state.
        /// </summary>
        private readonly object _controlStateLock = new();

        /// <summary>
        /// Stores original fan register values for chips with an active software override.
        /// </summary>
        private readonly Dictionary<uint, FintekChipControlState> _chipControlStates = new();

        /// <summary>
        /// Remembers restored channels so a later backend disposal does not reapply an override.
        /// </summary>
        private readonly HashSet<FanChannelKey> _restoredChannels = new();

        /// <summary>
        /// Stores the known basic fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_basicFanControlDescriptors =
        {
            new(0, "FINTEK.PWM1", "FINTEK.FAN1", "PWM #1", 0xA3),
            new(1, "FINTEK.PWM2", "FINTEK.FAN2", "PWM #2", 0xB3),
            new(2, "FINTEK.PWM3", "FINTEK.FAN3", "PWM #3", 0xC3),
        };

        /// <summary>
        /// Stores the known extended fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_extendedFanControlDescriptors =
        {
            new(0, "FINTEK.PWM1", "FINTEK.FAN1", "PWM #1", 0xA3),
            new(1, "FINTEK.PWM2", "FINTEK.FAN2", "PWM #2", 0xB3),
            new(2, "FINTEK.PWM3", "FINTEK.FAN3", "PWM #3", 0xC3),
            new(3, "FINTEK.PWM4", "FINTEK.FAN4", "PWM #4", 0xD3),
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

            // The chip profile defines register addresses and conversion behavior for each PWM
            // channel; failed reads are isolated so remaining channels stay available.
            var profile = GetFanControlProfile(chip.Identity.Chip);

            // Build a fan-control channel for every profile descriptor supported by the detected Fintek chip.
            foreach (var descriptor in profile.Descriptors)
            {
                FintekFanControlReading reading = default;

                try
                {
                    reading = ReadFanControl(access, chip.Index, descriptor, profile.CanWriteManualDuty, HasFanPWMEnable(chip.Identity.Chip));
                }
                catch (Exception ex)
                {
                    HardwareLog.Trace(
                        $"Fintek fan-control read failed: chip=#{chip.Index}, register=0x{descriptor.DutyRegister:X2}, " +
                        $"exception={ex.GetType().Name}: {ex.Message}");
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
                    ControlFamily       = profile.ControlFamily,
                    WriteSafetyNote     = profile.CanWriteManualDuty ? ManualOnlyWriteSafetyNote : ReadOnlyWriteSafetyNote,
                    ChannelIndex        = descriptor.ChannelIndex,
                    CurrentDutyRegister = descriptor.DutyRegister,
                    ManualDutyRegister  = descriptor.DutyRegister,
                    ModeRegister        = HasFanPWMEnable(chip.Identity.Chip) ? FanPWMEnableRegister : null,
                    CurrentDutyRaw      = reading.RawDuty,
                    CurrentDutyPercent  = reading.DutyPercent,
                    CurrentMode         = reading.Mode,
                    SupportedModes      = profile.CanWriteManualDuty
                        ? HasFanPWMEnable(chip.Identity.Chip) ? s_restorableFanControlModes : s_manualDutyFanControlModes
                        : Array.Empty<MainboardFanControlMode>(),
                    Registers           = CreateFanControlRegisters(descriptor, reading.RawDuty, profile.CanWriteManualDuty),
                    IsWriteRestricted   = !profile.CanWriteManualDuty,
                    CanSetManualDuty    = profile.CanWriteManualDuty,
                    CanSetAutomaticMode = profile.CanWriteManualDuty && HasFanPWMEnable(chip.Identity.Chip),
                });
            }

            if (controls.Count == 0)
            {
                HardwareLog.Warn(
                    $"Fintek fan-control provider returned no channels for chip #{chip.Index} ({chip.Identity.ChipName}). " +
                    $"Base=0x{chip.Info.BaseAddress:X4}, runtime=0x{chip.Info.RuntimeIndexPort:X4}/0x{chip.Info.RuntimeDataPort:X4}, " +
                    $"LDN=0x{chip.Info.LogicalDeviceNumber:X2}, access={chip.Info.AccessKind}, flags=0x{(uint)chip.Info.Flags:X8}.");
            }

            return controls;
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
            var profile = GetFanControlProfile(chip.Identity.Chip);

            if (!profile.CanWriteManualDuty
             || !profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, channelID),
                    out var descriptor))
            {
                return false;
            }

            try
            {
                if (HasFanPWMEnable(chip.Identity.Chip))
                {
                    return TrySetManagedManualDuty(access, chip.Index, descriptor, duty);
                }

                return WriteRuntimeRegister(access, chip.Index, descriptor.DutyRegister, duty);
            }
            catch (Exception ex)
            {
                HardwareLog.Warn(
                    $"Fintek manual fan-control write failed: chip=#{chip.Index}, channel='{channelID}', " +
                    $"register=0x{descriptor.DutyRegister:X2}, exception={ex.GetType().Name}: {ex.Message}");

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
            var profile = GetFanControlProfile(chip.Identity.Chip);

            return HasFanPWMEnable(chip.Identity.Chip)
                && profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, channelID),
                    out var descriptor)
                && TryRestoreOriginalFanControl(access, chip.Index, descriptor.ChannelIndex);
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
            var profile = GetFanControlProfile(chip.Identity.Chip);

            if (!profile.CanWriteManualDuty
             || (mode != MainboardFanControlMode.ManualDuty
              && mode != MainboardFanControlMode.AutomaticTemperature
              && mode != MainboardFanControlMode.AutomaticSpeed)
             || !profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, channelID),
                    out var descriptor))
            {
                return false;
            }

            if (HasFanPWMEnable(chip.Identity.Chip))
            {
                if (mode == MainboardFanControlMode.ManualDuty)
                {
                    // An RPM target's low byte is not a safe PWM duty. Require an explicit duty
                    // when switching from RPM mode instead of briefly driving an arbitrary output.
                    try
                    {
                        var modeRegister = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chip.Index, FanPWMEnableRegister);

                        if ((modeRegister & GetDutyCycleModeBit(descriptor.ChannelIndex)) == 0)
                        {
                            return false;
                        }

                        var duty = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chip.Index, descriptor.DutyRegister);

                        return duty.HasValue && TrySetManagedManualDuty(access, chip.Index, descriptor, duty.Value);
                    }
                    catch (Exception ex)
                    {
                        HardwareLog.Warn($"Fintek manual fan-control mode write failed: chip=#{chip.Index}, channel='{channelID}', exception={ex.GetType().Name}: {ex.Message}");

                        return false;
                    }
                }

                return mode is MainboardFanControlMode.AutomaticTemperature or MainboardFanControlMode.AutomaticSpeed
                    && TryRestoreOriginalFanControl(access, chip.Index, descriptor.ChannelIndex);
            }

            // Other Fintek families retain their established direct-duty behavior.
            return mode == MainboardFanControlMode.ManualDuty;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to refresh mutable fan-control state in previously discovered channels.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="controls">The previously discovered controls to update.</param>
        /// <returns><see langword="true"/> when every control was matched and refreshed; otherwise, <see langword="false"/>.</returns>
        internal bool TryRefreshFanControlStates(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardFanControlChannel> controls)
        {
            var profile      = GetFanControlProfile(chip.Identity.Chip);
            int matchedCount = 0;

            foreach (var control in controls)
            {
                if (!profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, control.ChannelID),
                    out var descriptor))
                {
                    continue;
                }

                ++matchedCount;

                FintekFanControlReading reading = default;

                try
                {
                    reading = ReadFanControl(access, chip.Index, descriptor, profile.CanWriteManualDuty, HasFanPWMEnable(chip.Identity.Chip));
                }
                catch (Exception ex)
                {
                    HardwareLog.Trace(
                        $"Fintek fan-control refresh failed: chip=#{chip.Index}, register=0x{descriptor.DutyRegister:X2}, " +
                        $"exception={ex.GetType().Name}: {ex.Message}");
                }

                control.CurrentDutyRaw     = reading.RawDuty;
                control.CurrentDutyPercent = reading.DutyPercent;
                control.CurrentMode        = reading.Mode;

                foreach (var register in control.Registers)
                {
                    if (register.Register != descriptor.DutyRegister)
                    {
                        continue;
                    }

                    UpdateDutyRegister(register, reading.RawDuty);
                }
            }

            return matchedCount == controls.Count;
        }

        /// <summary>
        /// Determines whether this provider has captured or already restored a fan's original registers.
        /// </summary>
        /// <param name="chipIndex">The owning chip index.</param>
        /// <param name="channelIndex">The fan channel index.</param>
        /// <returns><see langword="true"/> when the provider owns restoration for this channel.</returns>
        internal bool HasOriginalFanControlState(uint chipIndex, int channelIndex)
        {
            lock (_controlStateLock)
            {
                return _restoredChannels.Contains(new FanChannelKey(chipIndex, channelIndex))
                    || _chipControlStates.TryGetValue(chipIndex, out var state)
                    && (state.Fans.ContainsKey(channelIndex) || state.Fans.Count == 0);
            }
        }

        /// <summary>
        /// Restores the fan mode, target word and eventually the shared bank selector.
        /// </summary>
        /// <param name="access">The chip access backend.</param>
        /// <param name="chipIndex">The owning chip index.</param>
        /// <param name="channelIndex">The fan channel index.</param>
        /// <returns><see langword="true"/> when the original state was restored or was already restored.</returns>
        internal bool TryRestoreOriginalFanControl(IMainboardChipAccess access, uint chipIndex, int channelIndex)
        {
            lock (_controlStateLock)
            {
                if (!_chipControlStates.TryGetValue(chipIndex, out var state)
                 || !state.Fans.TryGetValue(channelIndex, out var original))
                {
                    if (_restoredChannels.Contains(new FanChannelKey(chipIndex, channelIndex)))
                    {
                        return true;
                    }

                    if (state != null && state.Fans.Count == 0)
                    {
                        try
                        {
                            using var busAccess = AcquireIsaBusAccess(access);

                            if (!WriteRuntimeRegister(access, chipIndex, FanFaultTRegister, state.OriginalBank))
                            {
                                return false;
                            }

                            _chipControlStates.Remove(chipIndex);
                            _restoredChannels.Add(new FanChannelKey(chipIndex, channelIndex));

                            return true;
                        }
                        catch (Exception ex)
                        {
                            HardwareLog.Warn($"Fintek fan register bank restore failed: chip=#{chipIndex}, exception={ex.GetType().Name}: {ex.Message}");

                            return false;
                        }
                    }

                    try
                    {
                        using var busAccess = AcquireIsaBusAccess(access);

                        var mode = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanPWMEnableRegister);

                        if (mode.HasValue && (mode.Value & GetManualModeBit(channelIndex)) == 0)
                        {
                            // Selecting Automatic while the BIOS already owns this fan is a no-op.
                            _restoredChannels.Add(new FanChannelKey(chipIndex, channelIndex));

                            return true;
                        }
                    }
                    catch (Exception ex)
                    {
                        HardwareLog.Warn($"Fintek fan-control mode read failed: chip=#{chipIndex}, channel={channelIndex}, exception={ex.GetType().Name}: {ex.Message}");
                    }

                    return false;
                }

                try
                {
                    using var busAccess = AcquireIsaBusAccess(access);

                    var bank = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanFaultTRegister);

                    if (!bank.HasValue)
                    {
                        return false;
                    }

                    if ((bank.Value & FanProgramSelectMask) != 0)
                    {
                        if (!WriteRuntimeRegister(access, chipIndex, FanFaultTRegister, (byte)(bank.Value & ~FanProgramSelectMask)))
                        {
                            return false;
                        }
                    }

                    var mode = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanPWMEnableRegister);
                    var mask = GetFanModeMask(channelIndex);

                    if (!mode.HasValue
                     || !WriteRuntimeRegister(access, chipIndex, FanPWMEnableRegister, (byte)((mode.Value & ~mask) | original.ModeBits))
                     || !WriteRuntimeRegister(access, chipIndex, original.TargetRegister, (byte)(original.TargetWord >> 8))
                     || !WriteRuntimeRegister(access, chipIndex, (ushort)(original.TargetRegister + 1), (byte)original.TargetWord))
                    {
                        return false;
                    }

                    if (state.Fans.Count == 1)
                    {
                        if (!WriteRuntimeRegister(access, chipIndex, FanFaultTRegister, state.OriginalBank))
                        {
                            return false;
                        }
                    }

                    state.Fans.Remove(channelIndex);
                    _restoredChannels.Add(new FanChannelKey(chipIndex, channelIndex));

                    if (state.Fans.Count == 0)
                    {
                        _chipControlStates.Remove(chipIndex);
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    HardwareLog.Warn($"Fintek fan-control restore failed: chip=#{chipIndex}, channel={channelIndex}, exception={ex.GetType().Name}: {ex.Message}");

                    return false;
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Acquires the shared ISA bus mutex when the access backend provides one.
        /// </summary>
        /// <param name="access">The chip access backend.</param>
        /// <returns>The lock scope, or <see langword="null"/> for an in-memory backend.</returns>
        private static IDisposable AcquireIsaBusAccess(IMainboardChipAccess access)
        {
            return access is IMainboardChipAccessLockProvider lockProvider
                ? lockProvider.AcquireIsaBusAccess()
                : null;
        }

        /// <summary>
        /// Decodes the hardware mode bits without inferring manual control from a readable PWM byte.
        /// </summary>
        /// <param name="modeRegister">The current fan mode register.</param>
        /// <param name="channelIndex">The fan channel index.</param>
        /// <returns>The corresponding fan-control mode.</returns>
        private static MainboardFanControlMode DecodeFanMode(byte modeRegister, int channelIndex)
        {
            var modeBits = modeRegister & GetFanModeMask(channelIndex);

            if (modeBits == GetFanModeMask(channelIndex))
            {
                return MainboardFanControlMode.ManualDuty;
            }

            if (modeBits == GetDutyCycleModeBit(channelIndex))
            {
                return MainboardFanControlMode.AutomaticTemperature;
            }

            return modeBits == 0
                ? MainboardFanControlMode.AutomaticSpeed
                : MainboardFanControlMode.Unknown;
        }

        /// <summary>
        /// Gets the duty-cycle bit for one fan in the shared mode register.
        /// </summary>
        /// <param name="channelIndex">The fan channel index.</param>
        /// <returns>The fan's duty-cycle bit.</returns>
        private static byte GetDutyCycleModeBit(int channelIndex)
        {
            return (byte)(1 << (2 * channelIndex));
        }

        /// <summary>
        /// Gets the manual-control bit for one fan in the shared mode register.
        /// </summary>
        /// <param name="channelIndex">The fan channel index.</param>
        /// <returns>The fan's manual-control bit.</returns>
        private static byte GetManualModeBit(int channelIndex)
        {
            return (byte)(2 << (2 * channelIndex));
        }

        /// <summary>
        /// Gets both mode bits for one fan.
        /// </summary>
        /// <param name="channelIndex">The fan channel index.</param>
        /// <returns>The fan's two-bit mode mask.</returns>
        private static byte GetFanModeMask(int channelIndex)
        {
            return (byte)(3 << (2 * channelIndex));
        }

        /// <summary>
        /// Selects the F71882FG fan register map used by the three hardware-verified chip IDs.
        /// </summary>
        /// <param name="chip">The detected chip model.</param>
        /// <returns><see langword="true"/> when the manual mode bits must be programmed.</returns>
        private static bool HasFanPWMEnable(MainboardChipModel chip)
        {
            return chip is MainboardChipModel.FintekF71889ED
                or MainboardChipModel.FintekF71879AF71889A
                or MainboardChipModel.FintekF71878ADF71868AD;
        }

        /// <summary>
        /// Reads one Fintek control using the chip's duty or RPM target mode.
        /// </summary>
        /// <param name="access">The chip access backend.</param>
        /// <param name="chipIndex">The owning chip index.</param>
        /// <param name="descriptor">The fan channel descriptor.</param>
        /// <param name="canWrite">Whether this profile permits manual writes.</param>
        /// <param name="modeAware">Whether the F71882FG mode register applies.</param>
        /// <returns>The current duty or RPM-derived control reading.</returns>
        private static FintekFanControlReading ReadFanControl(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            bool canWrite,
            bool modeAware)
        {
            using var busAccess = AcquireIsaBusAccess(access);

            if (!modeAware)
            {
                var duty = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, descriptor.DutyRegister);

                return new FintekFanControlReading(
                    duty,
                    duty.HasValue ? MainboardFanControlValueUtilities.ToPercentage(duty.Value) : null,
                    canWrite ? MainboardFanControlMode.ManualDuty : MainboardFanControlMode.Unknown);
            }

            var modeRegister = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanPWMEnableRegister);
            var mode         = modeRegister.HasValue ? DecodeFanMode(modeRegister.Value, descriptor.ChannelIndex) : MainboardFanControlMode.Unknown;

            if ((modeRegister & GetDutyCycleModeBit(descriptor.ChannelIndex)) != 0)
            {
                var duty = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, descriptor.DutyRegister);

                return new FintekFanControlReading(duty, duty.HasValue ? MainboardFanControlValueUtilities.ToPercentage(duty.Value) : null, mode);
            }

            // In RPM mode the low target byte is not a PWM duty; derive the displayed level from
            // the full-speed and target tachometer counts instead.
            var target    = ReadRuntimeWord(access, chipIndex, (ushort)(descriptor.DutyRegister - 1));
            var fullSpeed = ReadRuntimeWord(access, chipIndex, (ushort)(descriptor.DutyRegister + 1));

            if (!target.HasValue || !fullSpeed.HasValue)
            {
                return new FintekFanControlReading(null, null, mode);
            }

            var percent = target.Value == 0 || fullSpeed.Value == 0
                ? 0D
                : Math.Min(100D, fullSpeed.Value * 100D / target.Value);

            return new FintekFanControlReading(null, percent, mode);
        }

        /// <summary>
        /// Reads the high and low bytes of one Fintek fan target word.
        /// </summary>
        /// <param name="access">The chip access backend.</param>
        /// <param name="chipIndex">The owning chip index.</param>
        /// <param name="highRegister">The high-byte register address.</param>
        /// <returns>The 16-bit register value, or <see langword="null"/> when a read fails.</returns>
        private static ushort? ReadRuntimeWord(IMainboardChipAccess access, uint chipIndex, ushort highRegister)
        {
            var high = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, highRegister);
            var low  = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, (ushort)(highRegister + 1));

            return high.HasValue && low.HasValue
                 ? (ushort)((high.Value << 8) | low.Value)
                 : null;
        }

        /// <summary>
        /// Saves the original registers and enables manual duty before writing the PWM value.
        /// </summary>
        /// <param name="access">The chip access backend.</param>
        /// <param name="chipIndex">The owning chip index.</param>
        /// <param name="descriptor">The fan channel descriptor.</param>
        /// <param name="duty">The requested PWM duty.</param>
        /// <returns><see langword="true"/> when the complete mode and duty update succeeded.</returns>
        private bool TrySetManagedManualDuty(IMainboardChipAccess access, uint chipIndex, FanControlDescriptor descriptor, byte duty)
        {
            bool createdChipState    = false;
            bool createdFanState     = false;
            bool restoreAfterFailure = false;

            lock (_controlStateLock)
            {
                try
                {
                    using var busAccess = AcquireIsaBusAccess(access);

                    if (!_chipControlStates.TryGetValue(chipIndex, out var chipState))
                    {
                        var originalBank = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanFaultTRegister);

                        if (!originalBank.HasValue)
                        {
                            return false;
                        }

                        chipState = new FintekChipControlState(originalBank.Value);
                        _chipControlStates.Add(chipIndex, chipState);

                        createdChipState = true;

                        if (!WriteRuntimeRegister(access, chipIndex, FanFaultTRegister, (byte)(originalBank.Value & ~FanProgramSelectMask)))
                        {
                            _chipControlStates.Remove(chipIndex);
                            return false;
                        }
                    }
                    else
                    {
                        var bank = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanFaultTRegister);

                        if (!bank.HasValue)
                        {
                            return false;
                        }

                        if ((bank.Value & FanProgramSelectMask) != 0)
                        {
                            if (!WriteRuntimeRegister(access, chipIndex, FanFaultTRegister, (byte)(bank.Value & ~FanProgramSelectMask)))
                            {
                                return false;
                            }
                        }
                    }

                    if (!chipState.Fans.ContainsKey(descriptor.ChannelIndex))
                    {
                        var mode = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanPWMEnableRegister);

                        var targetRegister = (ushort)(descriptor.DutyRegister - 1);
                        var target = ReadRuntimeWord(access, chipIndex, targetRegister);

                        if (!mode.HasValue || !target.HasValue)
                        {
                            restoreAfterFailure = true;
                            return false;
                        }

                        chipState.Fans.Add(
                            descriptor.ChannelIndex,
                            new FintekSavedFanControlState((byte)(mode.Value & GetFanModeMask(descriptor.ChannelIndex)), targetRegister, target.Value));

                        _restoredChannels.Remove(new FanChannelKey(chipIndex, descriptor.ChannelIndex));

                        createdFanState = true;
                    }

                    var currentMode = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chipIndex, FanPWMEnableRegister);

                    if (!currentMode.HasValue
                     || !WriteRuntimeRegister(access, chipIndex, FanPWMEnableRegister, (byte)(currentMode.Value | GetFanModeMask(descriptor.ChannelIndex)))
                     || !WriteRuntimeRegister(access, chipIndex, descriptor.DutyRegister, duty))
                    {
                        restoreAfterFailure = true;
                        return false;
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    HardwareLog.Warn($"Fintek manual fan-control mode/duty write failed: chip=#{chipIndex}, channel={descriptor.ChannelIndex}, exception={ex.GetType().Name}: {ex.Message}");

                    if (createdFanState
                     || _chipControlStates.TryGetValue(chipIndex, out var activeState)
                     && activeState.Fans.ContainsKey(descriptor.ChannelIndex))
                    {
                        TryRestoreOriginalFanControl(access, chipIndex, descriptor.ChannelIndex);
                    }
                    else if (createdChipState && _chipControlStates.TryGetValue(chipIndex, out var chipState))
                    {
                        try
                        {
                            if (WriteRuntimeRegister(access, chipIndex, FanFaultTRegister, chipState.OriginalBank))
                            {
                                _chipControlStates.Remove(chipIndex);
                            }
                        }
                        catch (Exception restoreException)
                        {
                            HardwareLog.Warn($"Fintek fan register bank restore failed: chip=#{chipIndex}, exception={restoreException.GetType().Name}: {restoreException.Message}");
                        }
                    }

                    return false;
                }
                finally
                {
                    if (restoreAfterFailure)
                    {
                        TryRestoreOriginalFanControl(access, chipIndex, descriptor.ChannelIndex);
                    }
                }
            }
        }

        /// <summary>
        /// Creates fan control registers.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <param name="canWrite">The can write used by the operation.</param>
        /// <returns>The newly created fan control registers entries.</returns>
        private static IReadOnlyList<MainboardFanControlRegister> CreateFanControlRegisters(
            FanControlDescriptor descriptor,
            byte? duty,
            bool canWrite)
        {
            return new[]
            {
                new MainboardFanControlRegister
                {
                    Name         = "PWM duty",
                    Register     = descriptor.DutyRegister,
                    RawValue     = duty,
                    ValuePercent = duty.HasValue
                        ? MainboardFanControlValueUtilities.ToPercentage(duty.Value)
                        : null,
                    ValueName    = duty.HasValue
                        ? MainboardFanControlValueUtilities.FormatRawDutyPercentage(duty.Value)
                        : string.Empty,
                    CanWrite     = canWrite,
                },
            };
        }

        /// <summary>
        /// Updates the mutable value fields of a cached duty register.
        /// </summary>
        private static void UpdateDutyRegister(MainboardFanControlRegister register, byte? duty)
        {
            register.RawValue     = duty;
            register.ValuePercent = duty.HasValue
                ? MainboardFanControlValueUtilities.ToPercentage(duty.Value)
                : null;

            register.ValueName    = duty.HasValue
                ? MainboardFanControlValueUtilities.FormatRawDutyPercentage(duty.Value)
                : string.Empty;
        }

        /// <summary>
        /// Writes runtime register to the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns>Whether the register was written.</returns>
        private static bool WriteRuntimeRegister(IMainboardChipAccess access, uint chipIndex, ushort register, byte value)
        {
            return access.TryWriteRegister(chipIndex, MainboardChipRegisterSpace.Runtime, checked((byte)register), value, 0, MainboardChipRegisterAccessFlags.None, out _);
        }

        /// <summary>
        /// Retrieves fan control profile.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan control profile.</returns>
        private static FanControlProfile GetFanControlProfile(MainboardChipModel chip)
        {
            return SupportsExtendedFanControlProfile(chip)
                 ? new FanControlProfile(ExtendedFanControlFamily, s_extendedFanControlDescriptors, true)
                 : new FanControlProfile(BasicFanControlFamily, s_basicFanControlDescriptors, SupportsBasicManualFanControl(chip));
        }

        /// <summary>
        /// Determines whether basic manual fan control.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsBasicManualFanControl(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.FintekF71806FGF71872:
                case MainboardChipModel.FintekF71805FFG:
                case MainboardChipModel.FintekF71809U:
                case MainboardChipModel.FintekF71862F:
                case MainboardChipModel.FintekF71858:
                case MainboardChipModel.FintekF71882F71883:
                case MainboardChipModel.FintekF8000:
                case MainboardChipModel.FintekF71862FGF71863FG:
                case MainboardChipModel.FintekF71889F:
                case MainboardChipModel.FintekF71808E:
                case MainboardChipModel.FintekF71889ED:
                case MainboardChipModel.FintekF71808A:
                case MainboardChipModel.FintekF71877:
                case MainboardChipModel.FintekF71869AF71811:
                case MainboardChipModel.FintekF71879AF71889A:
                case MainboardChipModel.FintekF71811F71812:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Determines whether extended fan control profile.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsExtendedFanControlProfile(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.FintekF81865F:
                case MainboardChipModel.FintekF71869:
                case MainboardChipModel.FintekF71869AF71868AF71870A:
                case MainboardChipModel.FintekF81866:
                case MainboardChipModel.FintekF71868A:
                case MainboardChipModel.FintekF71878ADF71868AD:
                case MainboardChipModel.FintekF81804U:
                    return true;

                default:
                    return false;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies a fan channel on a specific chip.
        /// </summary>
        private readonly record struct FanChannelKey
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a fan channel on a specific chip.
            /// </summary>
            /// <param name="chipIndex">The chip index.</param>
            /// <param name="channelIndex">The fan channel index.</param>
            public FanChannelKey(uint chipIndex, int channelIndex)
            {
                ChipIndex    = chipIndex;
                ChannelIndex = channelIndex;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the chip index.
            /// </summary>
            public uint ChipIndex { get; }

            /// <summary>
            /// Gets the fan channel index.
            /// </summary>
            public int ChannelIndex { get; }

            #endregion
        }

        /// <summary>
        /// Holds the original bank selector and active fan overrides for one physical chip.
        /// </summary>
        private sealed class FintekChipControlState
        {
            #region Constructor

            /// <summary>
            /// Initializes the state with the bank selector present before the first override.
            /// </summary>
            /// <param name="originalBank">The original bank selector register.</param>
            public FintekChipControlState(byte originalBank)
            {
                OriginalBank = originalBank;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the original bank selector register.
            /// </summary>
            public byte OriginalBank { get; }

            /// <summary>
            /// Gets the saved fan registers for currently overridden channels.
            /// </summary>
            public Dictionary<int, FintekSavedFanControlState> Fans { get; } = new();

            #endregion
        }

        /// <summary>
        /// Represents one mode-aware control reading.
        /// </summary>
        private readonly struct FintekFanControlReading
        {
            #region Constructor

            /// <summary>
            /// Initializes the reading.
            /// </summary>
            /// <param name="rawDuty">The PWM byte, when the chip uses duty-cycle mode.</param>
            /// <param name="dutyPercent">The duty or RPM-derived control percentage.</param>
            /// <param name="mode">The actual mode decoded from the hardware.</param>
            public FintekFanControlReading(byte? rawDuty, double? dutyPercent, MainboardFanControlMode mode)
            {
                RawDuty     = rawDuty;
                DutyPercent = dutyPercent;
                Mode        = mode;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the raw PWM duty when duty-cycle mode is selected.
            /// </summary>
            public byte? RawDuty { get; }

            /// <summary>
            /// Gets the normalized duty or RPM-derived control level.
            /// </summary>
            public double? DutyPercent { get; }

            /// <summary>
            /// Gets the decoded control mode.
            /// </summary>
            public MainboardFanControlMode Mode { get; }

            #endregion
        }

        /// <summary>
        /// Preserves both fan mode bits and the complete target word before software control.
        /// </summary>
        private readonly struct FintekSavedFanControlState
        {
            #region Constructor

            /// <summary>
            /// Initializes the saved fan registers.
            /// </summary>
            /// <param name="modeBits">The fan's two original mode bits.</param>
            /// <param name="targetRegister">The high-byte address of the target word.</param>
            /// <param name="targetWord">The original target word.</param>
            public FintekSavedFanControlState(byte modeBits, ushort targetRegister, ushort targetWord)
            {
                ModeBits       = modeBits;
                TargetRegister = targetRegister;
                TargetWord     = targetWord;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the original two-bit fan mode.
            /// </summary>
            public byte ModeBits { get; }

            /// <summary>
            /// Gets the high-byte register of the saved target word.
            /// </summary>
            public ushort TargetRegister { get; }

            /// <summary>
            /// Gets the original 16-bit fan target.
            /// </summary>
            public ushort TargetWord { get; }

            #endregion
        }

        /// <summary>
        /// Represents fan control profile data.
        /// </summary>
        readonly struct FanControlProfile
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanControlProfile"/> class.
            /// </summary>
            /// <param name="controlFamily">The control family used by the operation.</param>
            /// <param name="descriptors">The descriptors used by the operation.</param>
            /// <param name="canWriteManualDuty">The can write manual duty used by the operation.</param>
            public FanControlProfile(string controlFamily, IReadOnlyList<FanControlDescriptor> descriptors, bool canWriteManualDuty)
            {
                ControlFamily      = controlFamily;
                Descriptors        = descriptors;
                CanWriteManualDuty = canWriteManualDuty;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the control family.
            /// </summary>
            public string ControlFamily { get; }

            /// <summary>
            /// Gets the descriptors associated with this instance.
            /// </summary>
            public IReadOnlyList<FanControlDescriptor> Descriptors { get; }

            /// <summary>
            /// Gets a value indicating whether write manual duty can be performed.
            /// </summary>
            public bool CanWriteManualDuty { get; }

            #endregion
        }

        /// <summary>
        /// Represents fan control descriptor data.
        /// </summary>
        readonly struct FanControlDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanControlDescriptor"/> class.
            /// </summary>
            /// <param name="channelIndex">The channel index used by the operation.</param>
            /// <param name="channelID">The channel identifier.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="dutyRegister">The duty register used by the operation.</param>
            public FanControlDescriptor(int channelIndex, string channelID, string sensorID, string name, ushort dutyRegister)
            {
                ChannelIndex = channelIndex;
                ChannelID    = channelID;
                SensorID     = sensorID;
                Name         = name;
                DutyRegister = dutyRegister;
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
            /// Gets the duty register.
            /// </summary>
            public ushort DutyRegister { get; }

            #endregion
        }

        #endregion
    }
}
