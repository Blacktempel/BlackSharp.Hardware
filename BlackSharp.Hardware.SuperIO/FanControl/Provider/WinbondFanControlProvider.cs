// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Provider;
using MainboardFanControlModeProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlModeProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;

namespace BlackSharp.Hardware.SuperIO.FanControl.Provider
{
    /// <summary>
    /// Provides Winbond fan control services to the hardware monitoring pipeline.
    /// </summary>
    public class WinbondFanControlProvider : WinbondSensorProvider, MainboardFanControlProvider, MainboardFanControlModeProvider
    {
        #region Fields

        /// <summary>
        /// Defines the fixed full duty raw value value used by this component.
        /// </summary>
        private const byte   FullDutyRawValue                                = 0xFF;

        /// <summary>
        /// Defines the bit shift applied when decoding fan control mode shift.
        /// </summary>
        private const byte   FanControlModeShift                             = 4;

        /// <summary>
        /// Defines the bit mask used to extract fan control mode mask.
        /// </summary>
        private const byte   FanControlModeMask                              = 0x70;

        /// <summary>
        /// Defines the bit mask used to extract fan control low nibble mask.
        /// </summary>
        private const byte   FanControlLowNibbleMask                         = 0x0F;

        /// <summary>
        /// Defines the fixed fan control manual mode register value value used by this component.
        /// </summary>
        private const byte   FanControlManualModeRegisterValue               = 0x00;

        /// <summary>
        /// Defines the fixed fan control automatic temperature mode register value value used by this component.
        /// </summary>
        private const byte   FanControlAutomaticTemperatureModeRegisterValue = 0x01;

        /// <summary>
        /// Defines the fixed modern basic fan control family value used by this component.
        /// </summary>
        private const string ModernBasicFanControlFamily                     = "Winbond W83627EHF-compatible PWM";

        /// <summary>
        /// Defines the fixed modern extended fan control family value used by this component.
        /// </summary>
        private const string ModernExtendedFanControlFamily                  = "Winbond W83627DHG/W83667HG-compatible PWM";

        /// <summary>
        /// Defines the fixed legacy readback fan control family value used by this component.
        /// </summary>
        private const string LegacyReadbackFanControlFamily                  = "Winbond legacy PWM readback";

        /// <summary>
        /// Gets the localized read-only write safety note.
        /// </summary>
        private static string ReadOnlyWriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesUnavailable);

        /// <summary>
        /// Stores the known supported fan control modes entries used by this component.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_supportedFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
            MainboardFanControlMode.AutomaticTemperature,
        };

        /// <summary>
        /// Stores the known basic fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_basicFanControlDescriptors =
        {
            new(0, "WINBOND.PWM1", "WINBOND.FAN1", "PWM #1", 0x001, 0x109, 0x102),
            new(1, "WINBOND.PWM2", "WINBOND.FAN2", "PWM #2", 0x003, 0x209, 0x202),
            new(2, "WINBOND.PWM3", "WINBOND.FAN3", "PWM #3", 0x011, 0x309, 0x302),
        };

        /// <summary>
        /// Stores the known extended fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_extendedFanControlDescriptors =
        {
            new(0, "WINBOND.PWM1", "WINBOND.FAN1", "PWM #1", 0x001, 0x109, 0x102),
            new(1, "WINBOND.PWM2", "WINBOND.FAN2", "PWM #2", 0x003, 0x209, 0x202),
            new(2, "WINBOND.PWM3", "WINBOND.FAN3", "PWM #3", 0x011, 0x309, 0x302),
            new(3, "WINBOND.PWM4", "WINBOND.FAN4", "PWM #4", 0x013, 0x809, 0x802),
            new(4, "WINBOND.PWM5", "WINBOND.FAN5", "PWM #5", 0x015, 0x909, 0x902),
        };

        /// <summary>
        /// Stores the known legacy readback fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_legacyReadbackFanControlDescriptors =
        {
            new(0, "WINBOND.PWM1", "WINBOND.FAN1", "PWM #1", 0x05A),
            new(1, "WINBOND.PWM2", "WINBOND.FAN2", "PWM #2", 0x05B),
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
            // Expose only channels backed by valid tachometer and control registers for the detected Winbond variant.
            var controls = new List<MainboardFanControlChannel>();

            var profile = GetFanControlProfile(chip.Identity.Chip);

            // Build each Winbond control channel from its profile-defined PWM and mode registers.
            foreach (var descriptor in profile.Descriptors)
            {
                var duty = TryReadRuntimeRegister(access, chip.Index, descriptor.CurrentDutyRegister);

                var modeRegister = descriptor.HasModeRegister
                    ? TryReadRuntimeRegister(access, chip.Index, descriptor.ModeRegister)
                    : null;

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
                    WriteSafetyNote     = profile.CanWrite ? string.Empty : ReadOnlyWriteSafetyNote,
                    ChannelIndex        = descriptor.ChannelIndex,
                    CurrentDutyRegister = descriptor.CurrentDutyRegister,
                    ManualDutyRegister  = descriptor.ManualDutyRegister,
                    ModeRegister        = descriptor.HasModeRegister ? descriptor.ModeRegister : (ushort?)null,
                    CurrentDutyRaw      = duty,
                    CurrentDutyPercent  = duty.HasValue
                        ? MainboardFanControlValueUtilities.ToPercentage(duty.Value)
                        : null,
                    CurrentMode = duty.HasValue && descriptor.HasModeRegister && modeRegister.HasValue
                        ? DecodeFanControlMode(duty.Value, modeRegister.Value)
                        : MainboardFanControlMode.Unknown,
                    SupportedModes      = profile.CanWrite ? s_supportedFanControlModes : Array.Empty<MainboardFanControlMode>(),
                    Registers           = CreateFanControlRegisters(descriptor, duty, modeRegister, profile.CanWrite),
                    IsWriteRestricted   = !profile.CanWrite,
                    CanSetManualDuty    = profile.CanWrite,
                    CanSetAutomaticMode = profile.CanWrite,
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
        /// <returns><see langword="true"/> when every control was matched and refreshed; otherwise, <see langword="false"/>.</returns>
        internal bool TryRefreshFanControlStates(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardFanControlChannel> controls)
        {
            var profile      = GetFanControlProfile(chip.Identity.Chip);
            int matchedCount = 0;

            // Update each previously discovered control channel with the latest duty and mode register values.
            foreach (var control in controls)
            {
                if (!profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, control.ChannelID),
                    out var descriptor))
                {
                    continue;
                }

                ++matchedCount;

                var duty = TryReadRuntimeRegister(access, chip.Index, descriptor.CurrentDutyRegister);

                var mode = descriptor.HasModeRegister
                    ? TryReadRuntimeRegister(access, chip.Index, descriptor.ModeRegister)
                    : null;

                control.CurrentDutyRaw     = duty;

                control.CurrentDutyPercent = duty.HasValue
                    ? MainboardFanControlValueUtilities.ToPercentage(duty.Value)
                    : null;

                control.CurrentMode = duty.HasValue && mode.HasValue
                    ? DecodeFanControlMode(duty.Value, mode.Value)
                    : MainboardFanControlMode.Unknown;

                // Update the mutable register values in the cached control channel.
                foreach (var register in control.Registers)
                {
                    if (register.Register == descriptor.CurrentDutyRegister
                     || register.Register == descriptor.ManualDutyRegister)
                    {
                        UpdateDutyRegister(register, duty);
                    }
                    else if (descriptor.HasModeRegister && register.Register == descriptor.ModeRegister)
                    {
                        register.RawValue  = mode;

                        register.ValueName = duty.HasValue && mode.HasValue
                            ? DecodeFanControlMode(duty.Value, mode.Value).ToString()
                            : string.Empty;
                    }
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
            var profile = GetFanControlProfile(chip.Identity.Chip);

            if (!profile.CanWrite
             || !profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, channelID),
                    out var descriptor))
            {
                return false;
            }

            try
            {
                return WriteFanControlMode(access, chip.Index, descriptor, MainboardFanControlMode.ManualDuty)
                    && WriteRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister, duty);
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
            var profile = GetFanControlProfile(chip.Identity.Chip);

            if (!profile.CanWrite
             || !profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, channelID),
                    out var descriptor))
            {
                return false;
            }

            try
            {
                return WriteFanControlMode(access, chip.Index, descriptor, MainboardFanControlMode.AutomaticTemperature);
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
            var profile = GetFanControlProfile(chip.Identity.Chip);

            if (!profile.CanWrite
             || !mode.Any(s_supportedFanControlModes)
             || !profile.Descriptors.TryGetFirst(
                    candidate => StringComparer.OrdinalIgnoreCase.Equals(candidate.ChannelID, channelID),
                    out var descriptor))
            {
                return false;
            }

            try
            {
                return WriteFanControlMode(access, chip.Index, descriptor, mode);
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Protected

        /// <summary>
        /// Determines whether legacy fan control readback is supported.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected virtual bool SupportsLegacyFanControlReadback(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.WinbondW83627HF2100:
                case MainboardChipModel.WinbondW83627HF:
                case MainboardChipModel.WinbondW83697HF:
                case MainboardChipModel.WinbondW83697UF:
                case MainboardChipModel.WinbondW83697SF:
                case MainboardChipModel.WinbondW83637HF:
                case MainboardChipModel.WinbondW83637HF8000:
                case MainboardChipModel.WinbondW83627THF:
                case MainboardChipModel.WinbondW83687THF:
                    return true;

                default:
                    return false;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Determines whether modern fan control writes are supported.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool SupportsModernFanControlWrites(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.WinbondW83627EHF:
                case MainboardChipModel.WinbondW83627EHG:
                case MainboardChipModel.WinbondW83627DHG:
                case MainboardChipModel.WinbondW83627DHGP:
                case MainboardChipModel.WinbondW83667HGA:
                case MainboardChipModel.WinbondW83667HGB:
                case MainboardChipModel.WinbondW83667HGI:
                case MainboardChipModel.WinbondW83667HGIA:
                case MainboardChipModel.WinbondW83667HGIB:
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates fan control registers.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <param name="modeRegister">The mode register used by the operation.</param>
        /// <param name="canWrite">The can write used by the operation.</param>
        /// <returns>The newly created fan control registers entries.</returns>
        private static IReadOnlyList<MainboardFanControlRegister> CreateFanControlRegisters(
            FanControlDescriptor descriptor,
            byte? duty,
            byte? modeRegister,
            bool canWrite)
        {
            // Expose live duty as read-only and keep the requested manual duty separate. Some
            // Winbond variants also provide a distinct mode register appended below.
            var registers = new List<MainboardFanControlRegister>
            {
                new MainboardFanControlRegister
                {
                    Name         = "Current duty",
                    Register     = descriptor.CurrentDutyRegister,
                    RawValue     = duty,
                    ValuePercent = duty.HasValue
                        ? MainboardFanControlValueUtilities.ToPercentage(duty.Value)
                        : null,
                    ValueName    = duty.HasValue
                        ? MainboardFanControlValueUtilities.FormatRawDutyPercentage(duty.Value)
                        : string.Empty,
                    CanWrite     = false,
                },
                new MainboardFanControlRegister
                {
                    Name         = "Manual duty",
                    Register     = descriptor.ManualDutyRegister,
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

            if (descriptor.CurrentDutyRegister == descriptor.ManualDutyRegister)
            {
                registers.RemoveAt(1);
            }

            if (descriptor.HasModeRegister)
            {
                registers.Add(new MainboardFanControlRegister
                {
                    Name      = "Mode",
                    Register  = descriptor.ModeRegister,
                    RawValue  = modeRegister,
                    ValueName = duty.HasValue && modeRegister.HasValue
                        ? DecodeFanControlMode(duty.Value, modeRegister.Value).ToString()
                        : string.Empty,
                    CanWrite  = canWrite,
                });
            }

            return registers;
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

            register.ValueName = duty.HasValue
                ? MainboardFanControlValueUtilities.FormatRawDutyPercentage(duty.Value)
                : string.Empty;
        }

        /// <summary>
        /// Retrieves fan control profile.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan control profile.</returns>
        private FanControlProfile GetFanControlProfile(MainboardChipModel chip)
        {
            if (SupportsExtendedFanChannels(chip))
            {
                return SupportsExtendedFanControls(chip)
                     ? new FanControlProfile(ModernExtendedFanControlFamily, s_extendedFanControlDescriptors, SupportsModernFanControlWrites(chip))
                     : new FanControlProfile(ModernBasicFanControlFamily   , s_basicFanControlDescriptors   , SupportsModernFanControlWrites(chip));
            }

            if (SupportsLegacyFanControlReadback(chip))
            {
                return new FanControlProfile(LegacyReadbackFanControlFamily, s_legacyReadbackFanControlDescriptors, false);
            }

            return new FanControlProfile(string.Empty, Array.Empty<FanControlDescriptor>(), false);
        }

        /// <summary>
        /// Writes fan control mode to the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns>Whether the mode register was updated.</returns>
        private static bool WriteFanControlMode(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            MainboardFanControlMode mode)
        {
            if (!descriptor.HasModeRegister)
            {
                return true;
            }

            var modeRegister = ReadRuntimeRegister(access, chipIndex, descriptor.ModeRegister);

            if (!modeRegister.HasValue)
            {
                return false;
            }

            modeRegister = (byte)(modeRegister.Value & FanControlLowNibbleMask);
            modeRegister |= (byte)(EncodeFanControlMode(mode) << FanControlModeShift);
            modeRegister &= (byte)(FanControlLowNibbleMask | FanControlModeMask);

            return WriteRuntimeRegister(access, chipIndex, descriptor.ModeRegister, modeRegister.Value);
        }

        /// <summary>
        /// Processes decode fan control mode for the Winbond fan control component.
        /// </summary>
        /// <param name="duty">The duty used by the operation.</param>
        /// <param name="modeRegister">The mode register used by the operation.</param>
        /// <returns>The value produced by decode fan control mode.</returns>
        private static MainboardFanControlMode DecodeFanControlMode(byte duty, byte modeRegister)
        {
            var mode = (modeRegister >> FanControlModeShift) & 0x07;

            if (mode == FanControlManualModeRegisterValue)
            {
                return duty == FullDutyRawValue ? MainboardFanControlMode.Off : MainboardFanControlMode.ManualDuty;
            }

            return mode == FanControlAutomaticTemperatureModeRegisterValue
                  ? MainboardFanControlMode.AutomaticTemperature
                  : MainboardFanControlMode.Unknown;
        }

        /// <summary>
        /// Processes encode fan control mode for the Winbond fan control component.
        /// </summary>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns>The value produced by encode fan control mode.</returns>
        private static byte EncodeFanControlMode(MainboardFanControlMode mode)
        {
            return mode == MainboardFanControlMode.ManualDuty || mode == MainboardFanControlMode.Off
                  ? FanControlManualModeRegisterValue
                  : FanControlAutomaticTemperatureModeRegisterValue;
        }

        /// <summary>
        /// Determines whether extended fan controls.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsExtendedFanControls(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.WinbondW83627DHG:
                case MainboardChipModel.WinbondW83627DHGP:
                case MainboardChipModel.WinbondW83667HGA:
                case MainboardChipModel.WinbondW83667HGB:
                case MainboardChipModel.WinbondW83667HGI:
                case MainboardChipModel.WinbondW83667HGIA:
                case MainboardChipModel.WinbondW83667HGIB:
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Nested Types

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
            /// <param name="canWrite">The can write used by the operation.</param>
            public FanControlProfile(string controlFamily, IReadOnlyList<FanControlDescriptor> descriptors, bool canWrite)
            {
                ControlFamily = controlFamily;
                Descriptors   = descriptors;
                CanWrite      = canWrite;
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
            /// Gets a value indicating whether write can be performed.
            /// </summary>
            public bool CanWrite { get; }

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
            /// <param name="currentDutyRegister">The current duty register used by the operation.</param>
            /// <param name="manualDutyRegister">The manual duty register used by the operation.</param>
            /// <param name="modeRegister">The mode register used by the operation.</param>
            public FanControlDescriptor(
                int channelIndex,
                string channelID,
                string sensorID,
                string name,
                ushort currentDutyRegister,
                ushort manualDutyRegister,
                ushort modeRegister)
                : this(channelIndex, channelID, sensorID, name, currentDutyRegister, manualDutyRegister, modeRegister, true)
            {
            }

            /// <summary>
            /// Initializes a new instance of the <see cref="FanControlDescriptor"/> class.
            /// </summary>
            /// <param name="channelIndex">The channel index used by the operation.</param>
            /// <param name="channelID">The channel identifier.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="dutyRegister">The duty register used by the operation.</param>
            public FanControlDescriptor(
                int channelIndex,
                string channelID,
                string sensorID,
                string name,
                ushort dutyRegister)
                : this(channelIndex, channelID, sensorID, name, dutyRegister, dutyRegister, 0, false)
            {
            }

            /// <summary>
            /// Initializes a new instance of the <see cref="FanControlDescriptor"/> class.
            /// </summary>
            /// <param name="channelIndex">The channel index used by the operation.</param>
            /// <param name="channelID">The channel identifier.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="currentDutyRegister">The current duty register used by the operation.</param>
            /// <param name="manualDutyRegister">The manual duty register used by the operation.</param>
            /// <param name="modeRegister">The mode register used by the operation.</param>
            /// <param name="hasModeRegister">The has mode register used by the operation.</param>
            FanControlDescriptor(
                int channelIndex,
                string channelID,
                string sensorID,
                string name,
                ushort currentDutyRegister,
                ushort manualDutyRegister,
                ushort modeRegister,
                bool hasModeRegister)
            {
                ChannelIndex        = channelIndex;
                ChannelID           = channelID;
                SensorID            = sensorID;
                Name                = name;
                CurrentDutyRegister = currentDutyRegister;
                ManualDutyRegister  = manualDutyRegister;
                ModeRegister        = modeRegister;
                HasModeRegister     = hasModeRegister;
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
            /// Gets the current duty register.
            /// </summary>
            public ushort CurrentDutyRegister { get; }

            /// <summary>
            /// Gets the manual duty register.
            /// </summary>
            public ushort ManualDutyRegister { get; }

            /// <summary>
            /// Gets the mode register.
            /// </summary>
            public ushort ModeRegister { get; }

            /// <summary>
            /// Gets a value indicating whether this instance has mode register.
            /// </summary>
            public bool HasModeRegister { get; }

            #endregion
        }

        #endregion
    }
}
