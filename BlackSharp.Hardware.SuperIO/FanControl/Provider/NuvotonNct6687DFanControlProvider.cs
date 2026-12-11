// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Provider;
using MainboardBoardAwareFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardBoardAwareFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Identity.MainboardIdentity, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlModeProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlModeProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;

namespace BlackSharp.Hardware.SuperIO.FanControl.Provider
{
    /// <summary>
    /// Provides Nuvoton NCT6687D fan control services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class NuvotonNct6687DFanControlProvider :
        NuvotonNct6687DSensorProvider,
        MainboardFanControlProvider,
        MainboardFanControlModeProvider,
        MainboardBoardAwareFanControlProvider
    {
        #region Constructor

        /// <summary>
        /// Creates a fan control provider with a system clock.
        /// </summary>
        public NuvotonNct6687DFanControlProvider()
            : this(new NuvotonFanControlClock())
        {
        }

        /// <summary>
        /// Creates a fan control provider with the supplied clock.
        /// </summary>
        /// <param name="clock">The clock used for fan controller delays and polling timeouts.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="clock"/> is <see langword="null"/>.</exception>
        internal NuvotonNct6687DFanControlProvider(NuvotonFanControlClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the hardware register used for fan control duty base register.
        /// </summary>
        private const ushort FanControlDutyBaseRegister                       = 0x160;

        /// <summary>
        /// Identifies the hardware register used for fan control manual duty base register.
        /// </summary>
        private const ushort FanControlManualDutyBaseRegister                 = 0xA28;

        /// <summary>
        /// Identifies the hardware register used for fan control configuration register.
        /// </summary>
        private const ushort FanControlConfigurationRegister                  = 0xA01;

        /// <summary>
        /// Identifies the hardware register used for customer ID register.
        /// </summary>
        private const ushort CustomerIDRegister                               = 0x602;

        /// <summary>
        /// Defines the fixed known writable fan control customer ID value used by this component.
        /// </summary>
        private const ushort KnownWritableFanControlCustomerID                = 0x0A0E;

        /// <summary>
        /// Identifies the hardware register used for invalid fan control register.
        /// </summary>
        private const ushort InvalidFanControlRegister                        = 0xFFF;

        /// <summary>
        /// Identifies the hardware register used for NCT6687DR fan engine status register.
        /// </summary>
        private const ushort Nct6687DRFanEngineStatusRegister                 = 0xCF8;

        /// <summary>
        /// Defines the fixed fan control configuration request value value used by this component.
        /// </summary>
        private const byte   FanControlConfigurationRequestValue              = 0x80;

        /// <summary>
        /// Defines the fixed fan control configuration done value value used by this component.
        /// </summary>
        private const byte   FanControlConfigurationDoneValue                 = 0x40;

        /// <summary>
        /// Defines the bit mask used to extract NCT6687DR fan configuration request update mask.
        /// </summary>
        private const byte   Nct6687DRFanConfigurationRequestUpdateMask       = 0x7F;

        /// <summary>
        /// Defines the bit mask used to extract NCT6687DR fan configuration done update mask.
        /// </summary>
        private const byte   Nct6687DRFanConfigurationDoneUpdateMask          = 0xBF;

        /// <summary>
        /// Defines the bit mask used to extract NCT6687DR fan configuration lock mask.
        /// </summary>
        private const byte   Nct6687DRFanConfigurationLockMask                = 1 << 6;

        /// <summary>
        /// Defines the bit mask used to extract NCT6687DR fan configuration phase mask.
        /// </summary>
        private const byte   Nct6687DRFanConfigurationPhaseMask               = 1 << 3;

        /// <summary>
        /// Defines the bit mask used to extract NCT6687DR fan configuration invalid mask.
        /// </summary>
        private const byte   Nct6687DRFanConfigurationInvalidMask             = 1 << 4;

        /// <summary>
        /// Defines the bit mask used to extract NCT6687DR fan configuration check done mask.
        /// </summary>
        private const byte   Nct6687DRFanConfigurationCheckDoneMask           = 1 << 5;

        /// <summary>
        /// Defines the fixed fan control family value used by this component.
        /// </summary>
        private const string FanControlFamily                                 = "Nuvoton NCT668x customer PWM";

        /// <summary>
        /// Defines the fixed NCT6687D classic fan control family value used by this component.
        /// </summary>
        private const string Nct6687DClassicFanControlFamily                  = "Nuvoton NCT6687D MSI PWM";

        /// <summary>
        /// Defines the fixed NCT6687DR fan control family value used by this component.
        /// </summary>
        private const string Nct6687DRFanControlFamily                        = "Nuvoton NCT6687D-R MSI direct PWM";

        /// <summary>
        /// Defines the fixed Nuvoton esio runtime transport value used by this component.
        /// </summary>
        private const string NuvotonEsioRuntimeTransport                      = "Nuvoton eSIO runtime";

        /// <summary>
        /// Defines the fixed NCT6687D classic fan control write kind value used by this component.
        /// </summary>
        private const string Nct6687DClassicFanControlWriteKind               = "NCT6687D fan configuration request";

        /// <summary>
        /// Defines the fixed NCT6687DR fan control write kind value used by this component.
        /// </summary>
        private const string Nct6687DRFanControlWriteKind                     = "NCT6687D-R fan configuration phase";

        /// <summary>
        /// Gets the localized read-only write safety note.
        /// </summary>
        private static string ReadOnlyWriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesUnavailable);

        /// <summary>
        /// Defines the expected size of fan control channel count.
        /// </summary>
        private const int    FanControlChannelCount                           = 8;

        /// <summary>
        /// Defines the fixed NCT6687D classic fan configuration delay milliseconds value used by this component.
        /// </summary>
        private const int    Nct6687DClassicFanConfigurationDelayMilliseconds = 50;

        /// <summary>
        /// Defines the fixed NCT6687DR fan configuration delay milliseconds value used by this component.
        /// </summary>
        private const int    Nct6687DRFanConfigurationDelayMilliseconds       = 10;

        /// <summary>
        /// Defines the maximum duration allowed for NCT6687DR fan configuration timeout milliseconds.
        /// </summary>
        private const int    Nct6687DRFanConfigurationTimeoutMilliseconds     = 1000;

        /// <summary>
        /// Specifies the delay between NCT6687DR status reads in milliseconds.
        /// </summary>
        private const int    Nct6687DRFanConfigurationPollDelayMilliseconds   = 1;

        /// <summary>
        /// Defines the fixed fan control write delay milliseconds value used by this component.
        /// </summary>
        private const int    FanControlWriteDelayMilliseconds                 = 2;

        /// <summary>
        /// Stores the known manual duty fan control modes entries used by this component.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_manualDutyFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
        };

        /// <summary>
        /// Stores the known direct PWM fan control modes entries used by this component.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_directPwmFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
            MainboardFanControlMode.SmartFanIV,
        };

        /// <summary>
        /// Stores the known fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_fanControlDescriptors = CreateFanControlDescriptors();

        /// <summary>
        /// Stores the known NCT6687DR fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_nct6687DRFanControlDescriptors = CreateNct6687DRFanControlDescriptors();

        /// <summary>
        /// Supplies elapsed time and delays for fan controller commands.
        /// </summary>
        private readonly NuvotonFanControlClock _clock;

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
            return GetFanControls(access, MainboardIdentity.Empty, chip);
        }

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(IMainboardChipAccess access, MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            var descriptors       = GetFanControlDescriptors(mainboard, chip);
            var isDirectPwm       = UsesNct6687DRDirectPwmEngine(descriptors);
            var isClassicNct6687D = UsesNct6687DClassicPwmEngine(descriptors, chip);
            var canSetManualDuty  = isDirectPwm || isClassicNct6687D || IsKnownWritableFanControlCustomer(access, chip.Index);
            var controls          = new List<MainboardFanControlChannel>();

            // Expose every descriptor for monitoring, but advertise writes only when the detected engine/customer contract is known safe.
            foreach (var descriptor in descriptors)
            {
                if (!IsValidFanControlRegister(descriptor.CurrentDutyRegister)
                 || !IsValidFanControlRegister(descriptor.ManualDutyRegister))
                {
                    continue;
                }

                var duty       = TryReadRuntimeRegister(access, chip.Index, descriptor.CurrentDutyRegister);
                var manualDuty = TryReadRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister );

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
                    ControlFamily       = GetFanControlFamily(descriptor, isClassicNct6687D),
                    WriteSafetyNote     = canSetManualDuty ? string.Empty : ReadOnlyWriteSafetyNote,
                    FanControlTransport = NuvotonEsioRuntimeTransport,
                    FanControlWriteKind = GetFanControlWriteKind(descriptor, isClassicNct6687D),
                    ChannelIndex        = descriptor.ChannelIndex,
                    CurrentDutyRegister = descriptor.CurrentDutyRegister,
                    ManualDutyRegister  = descriptor.ManualDutyRegister,
                    ModeRegister        = descriptor.ModeRegister,
                    CurrentDutyRaw      = duty,
                    ManualDutyRaw       = manualDuty,
                    CurrentDutyPercent  = duty.HasValue
                        ? MainboardFanControlValueUtilities.ToPercentage(duty.Value)
                        : null,
                    ManualDutyPercent   = manualDuty.HasValue
                        ? MainboardFanControlValueUtilities.ToPercentage(manualDuty.Value)
                        : null,
                    CurrentMode         = DecodeFanControlMode(access, chip.Index, descriptor, isClassicNct6687D, canSetManualDuty),
                    SupportedModes      = GetSupportedFanControlModes(descriptor, isClassicNct6687D, canSetManualDuty),
                    Registers           = CreateFanControlRegisters(access, chip.Index, descriptor, duty, manualDuty, canSetManualDuty),
                    IsWriteRestricted   = !canSetManualDuty,
                    CanSetManualDuty    = canSetManualDuty,
                    CanSetAutomaticMode = (descriptor.UsesNct6687DRDirectPwmEngine || isClassicNct6687D) && canSetManualDuty,
                });
            }

            return controls;
        }

        /// <summary>
        /// Attempts to refresh mutable fan-control state in previously discovered channels.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="controls">The previously discovered controls to update.</param>
        /// <returns><see langword="true"/> when every control was matched and refreshed; otherwise, <see langword="false"/>.</returns>
        internal bool TryRefreshFanControlStates(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardFanControlChannel> controls)
        {
            var descriptors       = GetFanControlDescriptors(mainboard, chip);
            var isDirectPwm       = UsesNct6687DRDirectPwmEngine(descriptors);
            var isClassicNct6687D = UsesNct6687DClassicPwmEngine(descriptors, chip);
            var canSetManualDuty  = isDirectPwm || isClassicNct6687D || IsKnownWritableFanControlCustomer(access, chip.Index);
            var modeValues        = new Dictionary<ushort, byte?>();

            var engineStatus      = isDirectPwm
                ? TryReadRuntimeRegister(access, chip.Index, Nct6687DRFanEngineStatusRegister)
                : null;

            int matchedCount = 0;

            // Refresh every control in the list, but only update those that match a known descriptor.
            foreach (var control in controls)
            {
                FanControlDescriptor descriptor = default;
                bool matched = false;

                // Match the control to a known descriptor by channel ID, ignoring case.
                foreach (var candidate in descriptors)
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

                var duty       = TryReadRuntimeRegister(access, chip.Index, descriptor.CurrentDutyRegister);
                var manualDuty = TryReadRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister );
                byte? mode     = null;

                if (IsValidFanControlRegister(descriptor.ModeRegister))
                {
                    if (!modeValues.TryGetValue(descriptor.ModeRegister, out mode))
                    {
                        modeValues.Add(
                            descriptor.ModeRegister,
                            mode = TryReadRuntimeRegister(access, chip.Index, descriptor.ModeRegister));
                    }
                }

                control.CurrentDutyRaw     = duty;
                control.ManualDutyRaw      = manualDuty;
                control.CurrentDutyPercent = duty.HasValue
                    ? MainboardFanControlValueUtilities.ToPercentage(duty.Value)
                    : null;

                control.ManualDutyPercent = manualDuty.HasValue
                    ? MainboardFanControlValueUtilities.ToPercentage(manualDuty.Value)
                    : null;

                control.CurrentMode = DecodeFanControlMode(
                    descriptor,
                    isClassicNct6687D,
                    canSetManualDuty,
                    mode);

                RefreshRegisterValues(control, descriptor, duty, manualDuty, mode, engineStatus);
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
            // NCT6687D revisions use three incompatible PWM engines. Dispatch by descriptor/chip
            // identity before touching any register.
            if (!TryGetFanControlDescriptor(channelID, out var descriptor))
            {
                return false;
            }

            if (descriptor.UsesNct6687DRDirectPwmEngine)
            {
                return TrySetNct6687DRManualFanDuty(access, chip, descriptor, duty);
            }

            if (IsNct6687DClassicFanControlChip(chip.Identity.Chip))
            {
                return TrySetNct6687DClassicManualFanDuty(access, chip, descriptor, duty);
            }

            if (!IsKnownWritableFanControlCustomer(access, chip.Index))
            {
                return false;
            }

            try
            {
                if (!WriteRuntimeRegister(access, chip.Index, descriptor.RequestRegister, FanControlConfigurationRequestValue))
                {
                    return false;
                }

                _clock.Sleep(FanControlWriteDelayMilliseconds);

                return WriteRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister, duty)
                    && WriteRuntimeRegister(access, chip.Index, descriptor.RequestRegister, FanControlConfigurationDoneValue);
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
            // NCT6687D revisions use three incompatible PWM engines. Dispatch by descriptor/chip
            // identity before touching any register.
            if (!TryGetFanControlDescriptor(channelID, out var descriptor))
            {
                return false;
            }

            if (descriptor.UsesNct6687DRDirectPwmEngine)
            {
                return TrySetNct6687DRAutomaticFanControl(access, chip, descriptor);
            }

            return IsNct6687DClassicFanControlChip(chip.Identity.Chip)
                && TrySetNct6687DClassicAutomaticFanControl(access, chip, descriptor);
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
            if (!TryGetFanControlDescriptor(channelID, out var descriptor))
            {
                return false;
            }

            if (descriptor.UsesNct6687DRDirectPwmEngine)
            {
                if (mode == MainboardFanControlMode.SmartFanIV || mode == MainboardFanControlMode.AutomaticTemperature)
                {
                    return TrySetNct6687DRAutomaticFanControl(access, chip, descriptor);
                }

                if (mode == MainboardFanControlMode.ManualDuty)
                {
                    var duty = TryReadRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister) ?? TryReadRuntimeRegister(access, chip.Index, descriptor.CurrentDutyRegister);

                    return duty.HasValue
                        && TrySetNct6687DRManualFanDuty(access, chip, descriptor, duty.Value);
                }

                return false;
            }

            if (IsNct6687DClassicFanControlChip(chip.Identity.Chip))
            {
                if (mode == MainboardFanControlMode.SmartFanIV || mode == MainboardFanControlMode.AutomaticTemperature)
                {
                    return TrySetNct6687DClassicAutomaticFanControl(access, chip, descriptor);
                }

                if (mode == MainboardFanControlMode.ManualDuty)
                {
                    var duty = TryReadRuntimeRegister(access, chip.Index, descriptor.CurrentDutyRegister) ?? TryReadRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister);

                    return duty.HasValue
                        && TrySetNct6687DClassicManualFanDuty(access, chip, descriptor, duty.Value);
                }

                return false;
            }

            if (mode != MainboardFanControlMode.ManualDuty || !IsKnownWritableFanControlCustomer(access, chip.Index))
            {
                return false;
            }

            // The validated NCT668x customer path has a direct manual-duty register sequence.
            // No globally safe automatic restore sequence is known for this family yet, so the
            // explicit mode call only confirms that the channel can be controlled manually.
            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates fan control registers.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <param name="manualDuty">The manual duty used by the operation.</param>
        /// <param name="canWrite">The can write used by the operation.</param>
        /// <returns>The newly created fan control registers entries.</returns>
        private static IReadOnlyList<MainboardFanControlRegister> CreateFanControlRegisters(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            byte? duty,
            byte? manualDuty,
            bool canWrite)
        {
            // Current duty is observational; only the dedicated manual-duty register is safe to
            // expose as writable under the caller's policy.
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
                    RawValue     = manualDuty,
                    ValuePercent = manualDuty.HasValue
                        ? MainboardFanControlValueUtilities.ToPercentage(manualDuty.Value)
                        : null,
                    ValueName    = manualDuty.HasValue
                        ? MainboardFanControlValueUtilities.FormatRawDutyPercentage(manualDuty.Value)
                        : string.Empty,
                    CanWrite     = canWrite,
                },
            };

            if (IsValidFanControlRegister(descriptor.ModeRegister))
            {
                // Mode polarity is fixed by this chip family: a set channel bit selects manual PWM.
                var mode     = TryReadRuntimeRegister(access, chipIndex, descriptor.ModeRegister);
                var bitMask  = descriptor.ModeBit >= 0 ? (byte)(1 << descriptor.ModeBit) : (byte)0;
                var modeName = string.Empty;

                if (mode.HasValue && bitMask != 0)
                {
                    modeName = (mode.Value & bitMask) != 0 ? "Manual" : "Automatic";
                }

                registers.Add(new MainboardFanControlRegister
                {
                    Name      = descriptor.UsesNct6687DRDirectPwmEngine ? "Manual mode bit" : "Manual mode",
                    Register  = descriptor.ModeRegister,
                    RawValue  = mode,
                    ValueName = modeName,
                    CanWrite  = canWrite,
                });
            }

            if (descriptor.UsesNct6687DRDirectPwmEngine)
            {
                // The NCT6687D-R path has an additional EC-owned engine whose status helps explain
                // why a written PWM value may not immediately control the fan.
                registers.Add(new MainboardFanControlRegister
                {
                    Name     = "EC fan engine status",
                    Register = Nct6687DRFanEngineStatusRegister,
                    RawValue = TryReadRuntimeRegister(access, chipIndex, Nct6687DRFanEngineStatusRegister),
                    CanWrite = false,
                });
            }

            return registers;
        }

        /// <summary>
        /// Creates fan control descriptors.
        /// </summary>
        /// <returns>The newly created fan control descriptors entries.</returns>
        private static FanControlDescriptor[] CreateFanControlDescriptors()
        {
            var descriptors = new FanControlDescriptor[FanControlChannelCount];

            // Populate the complete NCT6687D channel descriptor table with its banked runtime registers.
            for (int i = 0; i < descriptors.Length; ++i)
            {
                descriptors[i] = new FanControlDescriptor(
                    i,
                    $"NCT6687D.PWM{i + 1}",
                    $"NCT6687D.FAN{i + 1}",
                    $"PWM #{i + 1}",
                    (ushort)(FanControlDutyBaseRegister + i),
                    (ushort)(FanControlManualDutyBaseRegister + i),
                    FanControlConfigurationRegister,
                    0xA00,
                    i,
                    false);
            }

            return descriptors;
        }

        /// <summary>
        /// Creates NCT6687DR fan control descriptors.
        /// </summary>
        /// <returns>The newly created NCT6687DR fan control descriptors entries.</returns>
        private static FanControlDescriptor[] CreateNct6687DRFanControlDescriptors()
        {
            return new[]
            {
                CreateNct6687DRDescriptor(0 , "CPU Fan"       , 0x160, 0xA28, 0xA00, 0),
                CreateNct6687DRDescriptor(1 , "Pump Fan"      , 0x161, 0xA29, 0xA00, 1),
                CreateNct6687DRDescriptor(2 , "Chipset Fan"   , 0x162, 0xA2A, 0xA00, 2),
                CreateNct6687DRDescriptor(3 , "EZ-Connect Fan", 0x163, 0xA2B, 0xA00, 3),
                CreateNct6687DRDescriptor(9 , "System Fan #7" , 0xC93, 0x8E9, 0x80F, 1),
                CreateNct6687DRDescriptor(10, "System Fan #1" , 0xE05, 0x265, 0x80F, 7),
                CreateNct6687DRDescriptor(11, "System Fan #2" , 0xE04, 0x264, 0x80F, 6),
                CreateNct6687DRDescriptor(12, "System Fan #3" , 0xE03, 0x263, 0x80F, 5),
                CreateNct6687DRDescriptor(13, "System Fan #4" , 0xE02, 0x262, 0x80F, 4),
                CreateNct6687DRDescriptor(14, "System Fan #5" , 0xE01, 0x261, 0x80F, 3),
                CreateNct6687DRDescriptor(15, "System Fan #6" , 0xE00, 0x260, 0x80F, 2),
            };
        }

        /// <summary>
        /// Creates NCT6687DR descriptor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="currentDutyRegister">The current duty register used by the operation.</param>
        /// <param name="manualDutyRegister">The manual duty register used by the operation.</param>
        /// <param name="modeRegister">The mode register used by the operation.</param>
        /// <param name="modeBit">The mode bit used by the operation.</param>
        /// <returns>A new NCT6687DR descriptor instance.</returns>
        private static FanControlDescriptor CreateNct6687DRDescriptor(
            int channelIndex,
            string name,
            ushort currentDutyRegister,
            ushort manualDutyRegister,
            ushort modeRegister,
            int modeBit)
        {
            return new FanControlDescriptor(
                channelIndex,
                $"NCT6687DR.PWM{channelIndex + 1}",
                $"NCT6687D.FAN{channelIndex + 1}",
                name,
                currentDutyRegister,
                manualDutyRegister,
                FanControlConfigurationRegister,
                modeRegister,
                modeBit,
                true);
        }

        /// <summary>
        /// Determines whether known writable fan control customer.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsKnownWritableFanControlCustomer(IMainboardChipAccess access, uint chipIndex)
        {
            try
            {
                return ReadRuntimeWord(access, chipIndex, CustomerIDRegister) == KnownWritableFanControlCustomerID;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get fan control descriptor.
        /// </summary>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="descriptor">When this method returns, contains the descriptor result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetFanControlDescriptor(string channelID, out FanControlDescriptor descriptor)
        {
            if (TryGetFanControlDescriptor(channelID, s_fanControlDescriptors, out descriptor))
            {
                return true;
            }

            return TryGetFanControlDescriptor(channelID, s_nct6687DRFanControlDescriptors, out descriptor);
        }

        /// <summary>
        /// Attempts to get fan control descriptor.
        /// </summary>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <param name="descriptor">When this method returns, contains the descriptor result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetFanControlDescriptor(string channelID, IReadOnlyList<FanControlDescriptor> descriptors, out FanControlDescriptor descriptor)
        {
            foreach (var candidate in descriptors)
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
        /// Retrieves fan control descriptors.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan control descriptors entries.</returns>
        private static IReadOnlyList<FanControlDescriptor> GetFanControlDescriptors(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsNct6687DRFanControlLayout(mainboard, chip) ? s_nct6687DRFanControlDescriptors : s_fanControlDescriptors;
        }

        /// <summary>
        /// Determines whether NCT6687DR fan control layout.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsNct6687DRFanControlLayout(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            if (chip.Identity.Chip != MainboardChipModel.NuvotonNCT6687D
             && chip.Identity.Chip != MainboardChipModel.NuvotonNCT6687DR)
            {
                return false;
            }

            return Nct6687DLayout.UsesMsiNct6687DRLayout(mainboard);
        }

        /// <summary>
        /// Processes uses NCT6687DR direct PWM engine for the Nuvoton NCT6687D fan control component.
        /// </summary>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool UsesNct6687DRDirectPwmEngine(IReadOnlyList<FanControlDescriptor> descriptors)
        {
            return descriptors.Count > 0 && descriptors[0].UsesNct6687DRDirectPwmEngine;
        }

        /// <summary>
        /// Determines whether valid fan control register.
        /// </summary>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidFanControlRegister(ushort register)
        {
            return register != InvalidFanControlRegister;
        }

        /// <summary>
        /// Retrieves supported fan control modes.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="isClassicNct6687D">The is classic NCT6687D used by the operation.</param>
        /// <param name="canSetManualDuty">The can set manual duty used by the operation.</param>
        /// <returns>The requested supported fan control modes entries.</returns>
        private static IReadOnlyList<MainboardFanControlMode> GetSupportedFanControlModes(
            FanControlDescriptor descriptor,
            bool isClassicNct6687D,
            bool canSetManualDuty)
        {
            // Chips without a separate mode engine behave as manual-duty channels. Classic and
            // direct-engine revisions require reading their per-channel mode bit.
            if (!canSetManualDuty)
            {
                return Array.Empty<MainboardFanControlMode>();
            }

            return descriptor.UsesNct6687DRDirectPwmEngine || isClassicNct6687D ? s_directPwmFanControlModes : s_manualDutyFanControlModes;
        }

        /// <summary>
        /// Processes decode fan control mode for the Nuvoton NCT6687D fan control component.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="isClassicNct6687D">The is classic NCT6687D used by the operation.</param>
        /// <param name="canSetManualDuty">The can set manual duty used by the operation.</param>
        /// <returns>The value produced by decode fan control mode.</returns>
        private static MainboardFanControlMode DecodeFanControlMode(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            bool isClassicNct6687D,
            bool canSetManualDuty)
        {
            var mode = IsValidFanControlRegister(descriptor.ModeRegister)
                ? TryReadRuntimeRegister(access, chipIndex, descriptor.ModeRegister)
                : null;

            return DecodeFanControlMode(descriptor, isClassicNct6687D, canSetManualDuty, mode);
        }

        /// <summary>
        /// Decodes a fan-control mode from an already sampled mode register.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="isClassicNct6687D">The is classic NCT6687D used by the operation.</param>
        /// <param name="canSetManualDuty">The can set manual duty used by the operation.</param>
        /// <param name="mode">The sampled mode register value.</param>
        /// <returns>The decoded fan-control mode.</returns>
        private static MainboardFanControlMode DecodeFanControlMode(
            FanControlDescriptor descriptor,
            bool isClassicNct6687D,
            bool canSetManualDuty,
            byte? mode)
        {
            // Without write access the effective mode cannot be inferred safely. Otherwise classic
            // and direct-engine variants expose a mode bit, while simpler channels are manual-only.
            if (!canSetManualDuty)
            {
                return MainboardFanControlMode.Unknown;
            }

            if (!descriptor.UsesNct6687DRDirectPwmEngine && !isClassicNct6687D)
            {
                return MainboardFanControlMode.ManualDuty;
            }

            if (!IsValidFanControlRegister(descriptor.ModeRegister) || descriptor.ModeBit < 0)
            {
                return MainboardFanControlMode.ManualDuty;
            }

            if (!mode.HasValue)
            {
                return MainboardFanControlMode.Unknown;
            }

            var bitMask = (byte)(1 << descriptor.ModeBit);

            return (mode.Value & bitMask) != 0 ? MainboardFanControlMode.ManualDuty : MainboardFanControlMode.SmartFanIV;
        }

        /// <summary>
        /// Refreshes the mutable register models belonging to one cached control channel.
        /// </summary>
        private static void RefreshRegisterValues(
            MainboardFanControlChannel control,
            FanControlDescriptor descriptor,
            byte? duty,
            byte? manualDuty,
            byte? mode,
            byte? engineStatus)
        {
            foreach (var register in control.Registers)
            {
                if (register.Register == descriptor.CurrentDutyRegister)
                {
                    UpdateDutyRegister(register, duty);
                }
                else if (register.Register == descriptor.ManualDutyRegister)
                {
                    UpdateDutyRegister(register, manualDuty);
                }
                else if (register.Register == descriptor.ModeRegister)
                {
                    register.RawValue = mode;

                    register.ValueName = mode.HasValue && descriptor.ModeBit >= 0
                        ? ((mode.Value & (1 << descriptor.ModeBit)) != 0 ? "Manual" : "Automatic")
                        : string.Empty;
                }
                else if (descriptor.UsesNct6687DRDirectPwmEngine
                      && register.Register == Nct6687DRFanEngineStatusRegister)
                {
                    register.RawValue = engineStatus;
                }
            }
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
        /// Attempts to set NCT6687D classic manual fan duty.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetNct6687DClassicManualFanDuty(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            FanControlDescriptor descriptor,
            byte duty)
        {
            if (!IsValidNct6687DClassicFanControlDescriptor(descriptor))
            {
                return false;
            }

            try
            {
                using (AcquireNct6687DRFanConfigurationAccess(access))
                {
                    if (!UpdateNct6687DClassicManualModeBit(access, chip.Index, descriptor, true))
                    {
                        return false;
                    }

                    if (!WriteRuntimeRegister(access, chip.Index, descriptor.RequestRegister, FanControlConfigurationRequestValue))
                    {
                        return false;
                    }

                    _clock.Sleep(Nct6687DClassicFanConfigurationDelayMilliseconds);

                    if (!WriteRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister, duty)
                     || !WriteRuntimeRegister(access, chip.Index, descriptor.RequestRegister, FanControlConfigurationDoneValue))
                    {
                        return false;
                    }

                    _clock.Sleep(Nct6687DClassicFanConfigurationDelayMilliseconds);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set NCT6687D classic automatic fan control.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetNct6687DClassicAutomaticFanControl(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            FanControlDescriptor descriptor)
        {
            if (!IsValidNct6687DClassicFanControlDescriptor(descriptor))
            {
                return false;
            }

            try
            {
                using (AcquireNct6687DRFanConfigurationAccess(access))
                {
                    if (!UpdateNct6687DClassicManualModeBit(access, chip.Index, descriptor, false))
                    {
                        return false;
                    }

                    if (!WriteRuntimeRegister(access, chip.Index, descriptor.RequestRegister, FanControlConfigurationRequestValue))
                    {
                        return false;
                    }

                    _clock.Sleep(Nct6687DClassicFanConfigurationDelayMilliseconds);

                    if (!WriteRuntimeRegister(access, chip.Index, descriptor.RequestRegister, FanControlConfigurationDoneValue))
                    {
                        return false;
                    }

                    _clock.Sleep(Nct6687DClassicFanConfigurationDelayMilliseconds);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set NCT6687DR manual fan duty.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetNct6687DRManualFanDuty(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            FanControlDescriptor descriptor,
            byte duty)
        {
            // The direct PWM engine requires entering an EC configuration window, applying the
            // change, and verifying it. Make at most three firmware handoff attempts.
            if (!IsValidNct6687DRFanControlDescriptor(descriptor))
            {
                return false;
            }

            try
            {
                using (AcquireNct6687DRFanConfigurationAccess(access))
                {
                    // Retry the manual-duty transaction until the hardware accepts and reports the requested state.
                    for (int attempt = 0; attempt < 3; ++attempt)
                    {
                        if (!TryStartNct6687DRFanConfiguration(access, chip.Index, descriptor))
                        {
                            break;
                        }

                        if (!UpdateNct6687DRManualModeBit(access, chip.Index, descriptor, true)
                         || !WriteRuntimeRegister(access, chip.Index, descriptor.ManualDutyRegister, duty))
                        {
                            break;
                        }

                        if (TryCompleteNct6687DRFanConfiguration(access, chip.Index, descriptor))
                        {
                            return true;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        /// <summary>
        /// Attempts to set NCT6687DR automatic fan control.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetNct6687DRAutomaticFanControl(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            FanControlDescriptor descriptor)
        {
            // The direct PWM engine requires entering an EC configuration window, applying the
            // change, and verifying it. Make at most three firmware handoff attempts.
            if (!IsValidNct6687DRFanControlDescriptor(descriptor))
            {
                return false;
            }

            try
            {
                using (AcquireNct6687DRFanConfigurationAccess(access))
                {
                    // Retry automatic-mode restoration until the controller confirms the expected configuration.
                    for (int attempt = 0; attempt < 3; ++attempt)
                    {
                        if (!TryStartNct6687DRFanConfiguration(access, chip.Index, descriptor))
                        {
                            break;
                        }

                        if (!UpdateNct6687DRManualModeBit(access, chip.Index, descriptor, false))
                        {
                            break;
                        }

                        if (TryCompleteNct6687DRFanConfiguration(access, chip.Index, descriptor))
                        {
                            return true;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        /// <summary>
        /// Processes acquire NCT6687DR fan configuration access for the Nuvoton NCT6687D fan control component.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>The value produced by acquire NCT6687DR fan configuration access.</returns>
        private static IDisposable AcquireNct6687DRFanConfigurationAccess(IMainboardChipAccess access)
        {
            return access is IMainboardChipAccessLockProvider lockProvider
                 ? lockProvider.AcquireIsaBusAccess()
                 : NullDisposable.Instance;
        }

        /// <summary>
        /// Updates NCT6687DR manual mode bit.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="enabled">The enabled used by the operation.</param>
        /// <returns>Whether the manual-mode bit was updated.</returns>
        private static bool UpdateNct6687DRManualModeBit(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            bool enabled)
        {
            return UpdateManualModeBit(access, chipIndex, descriptor, enabled);
        }

        /// <summary>
        /// Updates NCT6687D classic manual mode bit.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="enabled">The enabled used by the operation.</param>
        /// <returns>Whether the manual-mode bit was updated.</returns>
        private static bool UpdateNct6687DClassicManualModeBit(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            bool enabled)
        {
            return UpdateManualModeBit(access, chipIndex, descriptor, enabled);
        }

        /// <summary>
        /// Updates manual mode bit.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="enabled">The enabled used by the operation.</param>
        /// <returns>Whether the manual-mode bit was updated.</returns>
        private static bool UpdateManualModeBit(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            bool enabled)
        {
            var bitMask = (byte)(1 << descriptor.ModeBit);
            var andMask = enabled ? byte.MaxValue : (byte)(byte.MaxValue ^ bitMask);
            var orMask  = enabled ? bitMask : (byte)0;

            return UpdateRuntimeRegister(access, chipIndex, descriptor.ModeRegister, andMask, orMask);
        }

        /// <summary>
        /// Attempts to start NCT6687DR fan configuration.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryStartNct6687DRFanConfiguration(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor)
        {
            var engineStatus = ReadRuntimeRegister(access, chipIndex, Nct6687DRFanEngineStatusRegister);

            // The D-R variant accepts writes only during its unlocked configuration phase; request that phase and poll for entry.
            if ((engineStatus & Nct6687DRFanConfigurationLockMask) == 0 && (engineStatus & Nct6687DRFanConfigurationPhaseMask) != 0)
            {
                return true;
            }

            var startedAt = _clock.Elapsed;
            bool requestAllowed = false;

            // Wait for an idle engine with no pending configuration request.
            while ((_clock.Elapsed - startedAt).TotalMilliseconds < Nct6687DRFanConfigurationTimeoutMilliseconds)
            {
                engineStatus = ReadRuntimeRegister(access, chipIndex, Nct6687DRFanEngineStatusRegister);

                if ((engineStatus & Nct6687DRFanConfigurationPhaseMask) == 0)
                {
                    var request = ReadRuntimeRegister(access, chipIndex, descriptor.RequestRegister);

                    if ((request & FanControlConfigurationRequestValue) == 0)
                    {
                        requestAllowed = true;
                        break;
                    }
                }

                _clock.Sleep(Nct6687DRFanConfigurationPollDelayMilliseconds);
            }

            if (!requestAllowed
             || !UpdateRuntimeRegister(
                access,
                chipIndex,
                descriptor.RequestRegister,
                Nct6687DRFanConfigurationRequestUpdateMask,
                FanControlConfigurationRequestValue))
            {
                return false;
            }

            _clock.Sleep(Nct6687DRFanConfigurationDelayMilliseconds);

            startedAt = _clock.Elapsed;

            // Poll until the controller enters the unlocked configuration phase requested above.
            while ((_clock.Elapsed - startedAt).TotalMilliseconds < Nct6687DRFanConfigurationTimeoutMilliseconds)
            {
                engineStatus = ReadRuntimeRegister(access, chipIndex, Nct6687DRFanEngineStatusRegister);

                if ((engineStatus & Nct6687DRFanConfigurationLockMask) == 0 && (engineStatus & Nct6687DRFanConfigurationPhaseMask) != 0)
                {
                    return true;
                }

                _clock.Sleep(Nct6687DRFanConfigurationPollDelayMilliseconds);
            }

            return false;
        }

        /// <summary>
        /// Signals the end of NCT6687DR fan configuration.
        /// </summary>
        /// <param name="access">The chip register access.</param>
        /// <param name="chipIndex">The fan controller's chip index.</param>
        /// <param name="descriptor">The selected fan channel's register layout.</param>
        /// <returns>
        /// <see langword="true"/> when the engine reports a completed check with the invalid bit clear.
        /// Otherwise, <see langword="false"/>.
        /// </returns>
        private bool TryCompleteNct6687DRFanConfiguration(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor)
        {
            // Require a readable status that shows the unlocked configuration phase.
            if (ReadRuntimeRegister(access, chipIndex, Nct6687DRFanEngineStatusRegister) is not byte currentStatus
             || (currentStatus & Nct6687DRFanConfigurationLockMask) != 0
             || (currentStatus & Nct6687DRFanConfigurationPhaseMask) == 0)
            {
                return false;
            }

            if (!UpdateRuntimeRegister(
                access,
                chipIndex,
                descriptor.RequestRegister,
                Nct6687DRFanConfigurationDoneUpdateMask,
                FanControlConfigurationDoneValue))
            {
                return false;
            }

            _clock.Sleep(Nct6687DRFanConfigurationDelayMilliseconds);

            var startedAt = _clock.Elapsed;

            // Poll for a completed check. Read the invalid bit from the same status sample.
            while ((_clock.Elapsed - startedAt).TotalMilliseconds < Nct6687DRFanConfigurationTimeoutMilliseconds)
            {
                if (ReadRuntimeRegister(access, chipIndex, Nct6687DRFanEngineStatusRegister) is byte status
                 && (status & Nct6687DRFanConfigurationCheckDoneMask) != 0)
                {
                    return (status & Nct6687DRFanConfigurationInvalidMask) == 0;
                }

                _clock.Sleep(Nct6687DRFanConfigurationPollDelayMilliseconds);
            }

            return false;
        }

        /// <summary>
        /// Determines whether valid NCT6687DR fan control descriptor.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidNct6687DRFanControlDescriptor(FanControlDescriptor descriptor)
        {
            return descriptor.UsesNct6687DRDirectPwmEngine
                && IsValidFanControlRegister(descriptor.ManualDutyRegister)
                && IsValidFanControlRegister(descriptor.RequestRegister)
                && IsValidFanControlRegister(descriptor.ModeRegister)
                && descriptor.ModeBit >= 0;
        }

        /// <summary>
        /// Determines whether valid NCT6687D classic fan control descriptor.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidNct6687DClassicFanControlDescriptor(FanControlDescriptor descriptor)
        {
            return !descriptor.UsesNct6687DRDirectPwmEngine
                && IsValidFanControlRegister(descriptor.ManualDutyRegister)
                && IsValidFanControlRegister(descriptor.RequestRegister)
                && IsValidFanControlRegister(descriptor.ModeRegister)
                && descriptor.ModeBit >= 0;
        }

        /// <summary>
        /// Processes uses NCT6687D classic PWM engine for the Nuvoton NCT6687D fan control component.
        /// </summary>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool UsesNct6687DClassicPwmEngine(IReadOnlyList<FanControlDescriptor> descriptors, MainboardChipDevice chip)
        {
            return !UsesNct6687DRDirectPwmEngine(descriptors)
                && IsNct6687DClassicFanControlChip(chip.Identity.Chip);
        }

        /// <summary>
        /// Determines whether NCT6687D classic fan control chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsNct6687DClassicFanControlChip(MainboardChipModel chip)
        {
            return chip == MainboardChipModel.NuvotonNCT6683DT
                || chip == MainboardChipModel.NuvotonNCT6686D
                || chip == MainboardChipModel.NuvotonNCT6687D
                || chip == MainboardChipModel.NuvotonNCT6687DR;
        }

        /// <summary>
        /// Retrieves fan control family.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="isClassicNct6687D">The is classic NCT6687D used by the operation.</param>
        /// <returns>The requested fan control family.</returns>
        private static string GetFanControlFamily(FanControlDescriptor descriptor, bool isClassicNct6687D)
        {
            if (descriptor.UsesNct6687DRDirectPwmEngine)
            {
                return Nct6687DRFanControlFamily;
            }

            return isClassicNct6687D ? Nct6687DClassicFanControlFamily : FanControlFamily;
        }

        /// <summary>
        /// Retrieves fan control write kind.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="isClassicNct6687D">The is classic NCT6687D used by the operation.</param>
        /// <returns>The requested fan control write kind.</returns>
        private static string GetFanControlWriteKind(FanControlDescriptor descriptor, bool isClassicNct6687D)
        {
            if (descriptor.UsesNct6687DRDirectPwmEngine)
            {
                return Nct6687DRFanControlWriteKind;
            }

            return isClassicNct6687D ? Nct6687DClassicFanControlWriteKind : string.Empty;
        }

        /// <summary>
        /// Updates runtime register.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="andMask">The and mask used by the operation.</param>
        /// <param name="orMask">The or mask used by the operation.</param>
        /// <returns>Whether the register was read and updated.</returns>
        private static bool UpdateRuntimeRegister(
            IMainboardChipAccess access,
            uint chipIndex,
            ushort register,
            byte andMask,
            byte orMask)
        {
            var value = ReadRuntimeRegister(access, chipIndex, register);

            return value.HasValue
                && WriteRuntimeRegister(access, chipIndex, register, (byte)((value.Value & andMask) | orMask));
        }

        #endregion

        #region Nested Types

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
            /// <param name="requestRegister">The request register used by the operation.</param>
            /// <param name="modeRegister">The mode register used by the operation.</param>
            /// <param name="modeBit">The mode bit used by the operation.</param>
            /// <param name="usesNct6687DRDirectPwmEngine">
            /// The uses NCT6687DR direct PWM engine used by the operation.
            /// </param>
            public FanControlDescriptor(
                int channelIndex,
                string channelID,
                string sensorID,
                string name,
                ushort currentDutyRegister,
                ushort manualDutyRegister,
                ushort requestRegister,
                ushort modeRegister,
                int modeBit,
                bool usesNct6687DRDirectPwmEngine)
            {
                ChannelIndex                 = channelIndex;
                ChannelID                    = channelID;
                SensorID                     = sensorID;
                Name                         = name;
                CurrentDutyRegister          = currentDutyRegister;
                ManualDutyRegister           = manualDutyRegister;
                RequestRegister              = requestRegister;
                ModeRegister                 = modeRegister;
                ModeBit                      = modeBit;
                UsesNct6687DRDirectPwmEngine = usesNct6687DRDirectPwmEngine;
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
            /// Gets the request register.
            /// </summary>
            public ushort RequestRegister { get; }

            /// <summary>
            /// Gets the mode register.
            /// </summary>
            public ushort ModeRegister { get; }

            /// <summary>
            /// Gets the mode bit.
            /// </summary>
            public int ModeBit { get; }

            /// <summary>
            /// Gets a value indicating whether s NCT6687DR direct PWM engine is enabled.
            /// </summary>
            public bool UsesNct6687DRDirectPwmEngine { get; }

            #endregion
        }

        /// <summary>
        /// Provides the null disposable implementation used by the hardware monitoring system.
        /// </summary>
        sealed class NullDisposable : IDisposable
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="NullDisposable"/> class.
            /// </summary>
            NullDisposable()
            {
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the shared instance state used across component instances.
            /// </summary>
            public static readonly NullDisposable Instance = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
