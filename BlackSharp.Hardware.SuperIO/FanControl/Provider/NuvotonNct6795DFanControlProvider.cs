// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Numerics;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Provider;
using MainboardFanControlConfigurationProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlConfigurationProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlCurveProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlCurveProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlModeProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlModeProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;

namespace BlackSharp.Hardware.SuperIO.FanControl.Provider
{
    /// <summary>
    /// Provides Nuvoton NCT6795D fan control services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class NuvotonNct6795DFanControlProvider :
        NuvotonNct6795DSensorProvider,
        MainboardFanControlProvider,
        MainboardFanControlModeProvider,
        MainboardFanControlCurveProvider,
        MainboardFanControlConfigurationProvider
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of maximum fan control channel count.
        /// </summary>
        private const int    MaximumFanControlChannelCount                   = 7;

        /// <summary>
        /// Defines the expected size of fan control curve point count.
        /// </summary>
        private const int    FanControlCurvePointCount                       = 5;

        /// <summary>
        /// Defines the byte offset used to locate fan control curve temperature offset in the native payload.
        /// </summary>
        private const ushort FanControlCurveTemperatureOffset                = 0x10;

        /// <summary>
        /// Defines the byte offset used to locate fan control curve output offset in the native payload.
        /// </summary>
        private const ushort FanControlCurveOutputOffset                     = 0x15;

        /// <summary>
        /// Defines the bit shift applied when decoding fan control mode shift.
        /// </summary>
        private const byte   FanControlModeShift                             = 4;

        /// <summary>
        /// Defines the bit mask used to extract fan control mode mask.
        /// </summary>
        private const byte   FanControlModeMask                              = 0x70;

        /// <summary>
        /// Defines the bit mask used to extract fan control mode low nibble mask.
        /// </summary>
        private const byte   FanControlModeLowNibbleMask                     = 0x0F;

        /// <summary>
        /// Defines the fixed fan control manual mode register value value used by this component.
        /// </summary>
        private const byte   FanControlManualModeRegisterValue               = 0x00;

        /// <summary>
        /// Defines the fixed fan control automatic temperature mode register value value used by this component.
        /// </summary>
        private const byte   FanControlAutomaticTemperatureModeRegisterValue = 0x01;

        /// <summary>
        /// Defines the fixed fan control automatic speed mode register value value used by this component.
        /// </summary>
        private const byte   FanControlAutomaticSpeedModeRegisterValue       = 0x02;

        /// <summary>
        /// Defines the fixed fan control SMART fan III mode register value value used by this component.
        /// </summary>
        private const byte   FanControlSmartFanIIIModeRegisterValue          = 0x03;

        /// <summary>
        /// Defines the fixed fan control SMART fan IV mode register value value used by this component.
        /// </summary>
        private const byte   FanControlSmartFanIVModeRegisterValue           = 0x04;

        /// <summary>
        /// Defines the fixed full duty raw value value used by this component.
        /// </summary>
        private const byte   FullDutyRawValue                                = 0xFF;

        /// <summary>
        /// Defines the fixed maximum curve temperature raw value value used by this component.
        /// </summary>
        private const byte   MaximumCurveTemperatureRawValue                 = 0x7F;

        /// <summary>
        /// Stores the known supported fan control modes entries used by this component.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_supportedFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
            MainboardFanControlMode.AutomaticTemperature,
            MainboardFanControlMode.AutomaticSpeed,
            MainboardFanControlMode.SmartFanIII,
            MainboardFanControlMode.SmartFanIV,
        };

        /// <summary>
        /// Stores the known legacy supported fan control modes entries used by this component.
        /// </summary>
        private static readonly MainboardFanControlMode[] s_legacySupportedFanControlModes =
        {
            MainboardFanControlMode.ManualDuty,
            MainboardFanControlMode.AutomaticTemperature,
            MainboardFanControlMode.AutomaticSpeed,
            MainboardFanControlMode.SmartFanIII,
        };

        /// <summary>
        /// Stores the known temperature source descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlTemperatureSourceDescriptor[] s_temperatureSourceDescriptors =
        {
            new(0x00, "SYSTIN"        ),
            new(0x01, "CPUTIN"        ),
            new(0x02, "AUXTIN0"       ),
            new(0x03, "AUXTIN1"       ),
            new(0x04, "AUXTIN2"       ),
            new(0x05, "AUXTIN3"       ),
            new(0x06, "PECI Agent 0"  ),
            new(0x07, "PCH/Chipset"   ),
            new(0x08, "SMBus Master 0"),
            new(0x09, "SMBus Master 1"),
            new(0x0A, "SMBus Master 2"),
            new(0x0B, "SMBus Master 3"),
        };

        /// <summary>
        /// Stores the known fan control descriptors entries used by this component.
        /// </summary>
        private static readonly FanControlDescriptor[] s_fanControlDescriptors =
        {
            new(0, "NCT6795D.PWM1", "NCT6795D.FAN1", "PWM #1", 0x001, 0x109, 0x102, 0x100, 0x101, 0x105, 0x106, 0x107, 0x108, 0x10A, 0x135),
            new(1, "NCT6795D.PWM2", "NCT6795D.FAN2", "PWM #2", 0x003, 0x209, 0x202, 0x200, 0x201, 0x205, 0x206, 0x207, 0x208, 0x20A, 0x235),
            new(2, "NCT6795D.PWM3", "NCT6795D.FAN3", "PWM #3", 0x011, 0x309, 0x302, 0x300, 0x301, 0x305, 0x306, 0x307, 0x308, 0x30A, 0x335),
            new(3, "NCT6795D.PWM4", "NCT6795D.FAN4", "PWM #4", 0x013, 0x809, 0x802, 0x800, 0x801, 0x805, 0x806, 0x807, 0x808, 0x80A, 0x835),
            new(4, "NCT6795D.PWM5", "NCT6795D.FAN5", "PWM #5", 0x015, 0x909, 0x902, 0x900, 0x901, 0x905, 0x906, 0x907, 0x908, 0x90A, 0x935),
            new(5, "NCT6795D.PWM6", "NCT6795D.FAN6", "PWM #6", 0xA09, 0xA09, 0xA02, 0xA00, 0xA01, 0xA05, 0xA06, 0xA07, 0xA08, 0xA0A, 0xA35),
            new(6, "NCT6795D.PWM7", "NCT6795D.FAN7", "PWM #7", 0xB09, 0xB09, 0xB02, 0xB00, 0xB01, 0xB05, 0xB06, 0xB07, 0xB08, 0xB0A, 0xB35),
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

            if (!SupportsNct67xxFanControlRegisters(chip.Identity.Chip))
            {
                return controls;
            }

            var channelCount = GetFanControlChannelCount(chip.Identity.Chip);

            // Describe every channel exposed by both the chip revision and the validated descriptor table.
            for (int i = 0; i < channelCount && i < s_fanControlDescriptors.Length; ++i)
            {
                var descriptor   = s_fanControlDescriptors[i];
                var duty         = TryReadRuntimeRegister(access, chip.Index, descriptor.CurrentDutyRegister);
                var modeRegister = TryReadRuntimeRegister(access, chip.Index, descriptor.ModeRegister       );
                var mode         = duty.HasValue && modeRegister.HasValue
                    ? DecodeFanControlMode(duty.Value, modeRegister.Value)
                    : MainboardFanControlMode.Unknown;

                controls.Add(CreateFanControlChannel(access, chip, descriptor, duty, mode));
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
            if (!SupportsNct67xxFanControlRegisters(chip.Identity.Chip))
            {
                return false;
            }

            var supportsCurvePoints = SupportsFanControlCurvePointRegisters(chip.Identity.Chip);
            int matchedCount        = 0;

            foreach (var control in controls)
            {
                if (!TryGetFanControlDescriptor(chip, control.ChannelID, out var descriptor)
                 || !HasExpectedCurvePointTopology(control, descriptor, supportsCurvePoints))
                {
                    continue;
                }

                ++matchedCount;

                // Read every unique register once. Full enumeration reads several of these values again while it
                // constructs channel, register, and curve models.
                var state = ReadFanControlState(access, chip.Index, descriptor);

                control.CurrentDutyRaw             = state.CurrentDuty;
                control.ManualDutyRaw              = state.ManualDuty;
                control.CurrentDutyPercent         = ToPercentage(state.CurrentDuty);
                control.ManualDutyPercent          = ToPercentage(state.ManualDuty);
                control.TemperatureSourceRaw       = state.TemperatureSource;
                control.TemperatureSourceName      = DecodeTemperatureSourceName(state.TemperatureSource);
                control.TargetTemperatureRaw       = state.TargetTemperature;
                control.TargetTemperatureCelsius   = state.TargetTemperature;
                control.StepUpTimeRaw              = state.StepUpTime;
                control.StepDownTimeRaw            = state.StepDownTime;
                control.StopOutputRaw              = state.StopOutput;
                control.StartOutputRaw             = state.StartOutput;
                control.StopTimeRaw                = state.StopTime;
                control.CriticalTemperatureRaw     = state.CriticalTemperature;
                control.CriticalTemperatureCelsius = state.CriticalTemperature;
                control.CurrentMode                = state.CurrentDuty.HasValue && state.Mode.HasValue
                    ? DecodeFanControlMode(state.CurrentDuty.Value, state.Mode.Value)
                    : MainboardFanControlMode.Unknown;

                RefreshFanControlRegisters(control, descriptor, state);

                if (supportsCurvePoints)
                {
                    RefreshFanControlCurvePoints(access, chip.Index, descriptor, control.CurvePoints);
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
            if (!SupportsNct67xxFanControlRegisters(chip.Identity.Chip) || !TryGetFanControlDescriptor(chip, channelID, out var descriptor))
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
            if (!SupportsNct67xxFanControlRegisters(chip.Identity.Chip) || !TryGetFanControlDescriptor(chip, channelID, out var descriptor))
            {
                return false;
            }

            try
            {
                return WriteFanControlMode(access, chip.Index, descriptor, GetDefaultAutomaticFanControlMode(chip.Identity.Chip));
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
            if (!SupportsNct67xxFanControlRegisters(chip.Identity.Chip)
             || !IsSupportedFanControlMode(chip.Identity.Chip, mode)
             || !TryGetFanControlDescriptor(chip, channelID, out var descriptor))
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

        /// <summary>
        /// Attempts to set fan control curve point.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="pointIndex">The point index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurvePoint(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            string channelID,
            int pointIndex,
            byte temperature,
            byte output)
        {
            // Validate chip capability, channel identity and curve-point index before calculating register addresses.
            if (!SupportsFanControlCurvePointRegisters(chip.Identity.Chip)
             || !TryGetFanControlDescriptor(chip, channelID, out var descriptor)
             || pointIndex < 0
             || pointIndex >= FanControlCurvePointCount)
            {
                return false;
            }

            if (temperature > 127)
            {
                return false;
            }

            try
            {
                // Temperature and output form one logical point and are written together by the helper.
                return WriteFanControlCurvePoint(access, chip.Index, descriptor, pointIndex, temperature, output);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set fan control curve.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="points">The points used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlCurve(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            string channelID,
            IReadOnlyList<MainboardFanControlCurvePoint> points)
        {
            if (!SupportsFanControlCurvePointRegisters(chip.Identity.Chip)
             || !TryGetFanControlDescriptor(chip, channelID, out var descriptor)
             || !TryCreateValidatedFanControlCurve(points, out var temperatures, out var outputs))
            {
                return false;
            }

            try
            {
                return WriteFanControlCurve(access, chip.Index, descriptor, temperatures, outputs);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set fan control configuration.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="configuration"/> is <see langword="null"/>.
        /// </exception>
        public bool TrySetFanControlConfiguration(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            string channelID,
            MainboardFanControlConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (!SupportsFanControlCurvePointRegisters(chip.Identity.Chip)
             || !TryGetFanControlDescriptor(chip, channelID, out var descriptor)
             || !TryCreateValidatedFanControlConfiguration(configuration, out var values))
            {
                return false;
            }

            try
            {
                return WriteFanControlConfiguration(access, chip.Index, descriptor, values);
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads one coherent set of live register values for a cached channel.
        /// </summary>
        private static FanControlStateSnapshot ReadFanControlState(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor)
        {
            var currentDuty = TryReadRuntimeRegister(access, chipIndex, descriptor.CurrentDutyRegister);
            var manualDuty  = descriptor.ManualDutyRegister == descriptor.CurrentDutyRegister
                ? currentDuty
                : TryReadRuntimeRegister(access, chipIndex, descriptor.ManualDutyRegister);

            return new FanControlStateSnapshot(
                currentDuty,
                manualDuty,
                TryReadRuntimeRegister(access, chipIndex, descriptor.ModeRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.TemperatureSourceRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.TargetTemperatureRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.StepUpTimeRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.StepDownTimeRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.StopOutputRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.StartOutputRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.StopTimeRegister),
                TryReadRuntimeRegister(access, chipIndex, descriptor.CriticalTemperatureRegister));
        }

        /// <summary>
        /// Determines whether a cached channel still has the static curve topology expected by its descriptor.
        /// </summary>
        private static bool HasExpectedCurvePointTopology(
            MainboardFanControlChannel control,
            FanControlDescriptor descriptor,
            bool supportsCurvePoints)
        {
            if (!supportsCurvePoints)
            {
                return control.CurvePoints.Count == 0;
            }

            if (control.CurvePoints.Count != FanControlCurvePointCount)
            {
                return false;
            }

            for (int i = 0; i < FanControlCurvePointCount; ++i)
            {
                var point = control.CurvePoints[i];

                if (point.PointIndex != i
                 || point.TemperatureRegister != descriptor.TemperatureSourceRegister + FanControlCurveTemperatureOffset + i
                 || point.OutputRegister      != descriptor.TemperatureSourceRegister + FanControlCurveOutputOffset      + i)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Refreshes cached register models from values already read for their owning channel.
        /// </summary>
        private static void RefreshFanControlRegisters(
            MainboardFanControlChannel control,
            FanControlDescriptor descriptor,
            FanControlStateSnapshot state)
        {
            foreach (var register in control.Registers)
            {
                if (register.Register == descriptor.CurrentDutyRegister)
                {
                    UpdatePercentageRegister(register, state.CurrentDuty);
                }
                else if (register.Register == descriptor.ManualDutyRegister)
                {
                    UpdatePercentageRegister(register, state.ManualDuty);
                }
                else if (register.Register == descriptor.ModeRegister)
                {
                    register.RawValue  = state.Mode;
                    register.ValueName = DecodeModeRegisterName(state.Mode);
                }
                else if (register.Register == descriptor.TemperatureSourceRegister)
                {
                    register.RawValue  = state.TemperatureSource;
                    register.ValueName = DecodeTemperatureSourceName(state.TemperatureSource);
                }
                else if (register.Register == descriptor.TargetTemperatureRegister)
                {
                    UpdateTemperatureRegister(register, state.TargetTemperature);
                }
                else if (register.Register == descriptor.StepUpTimeRegister)
                {
                    register.RawValue = state.StepUpTime;
                }
                else if (register.Register == descriptor.StepDownTimeRegister)
                {
                    register.RawValue = state.StepDownTime;
                }
                else if (register.Register == descriptor.StopOutputRegister)
                {
                    UpdatePercentageRegister(register, state.StopOutput);
                }
                else if (register.Register == descriptor.StartOutputRegister)
                {
                    UpdatePercentageRegister(register, state.StartOutput);
                }
                else if (register.Register == descriptor.StopTimeRegister)
                {
                    register.RawValue = state.StopTime;
                }
                else if (register.Register == descriptor.CriticalTemperatureRegister)
                {
                    UpdateTemperatureRegister(register, state.CriticalTemperature);
                }
            }
        }

        /// <summary>
        /// Refreshes cached curve-point models in place.
        /// </summary>
        private static void RefreshFanControlCurvePoints(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            IReadOnlyList<MainboardFanControlCurvePoint> points)
        {
            byte? previousTemperature = null;
            byte? previousOutput      = null;

            for (int i = 0; i < FanControlCurvePointCount; ++i)
            {
                var point          = points[i];
                var temperatureRaw = TryReadRuntimeRegister(access, chipIndex, point.TemperatureRegister);
                var outputRaw      = TryReadRuntimeRegister(access, chipIndex, point.OutputRegister);

                point.TemperatureRaw               = temperatureRaw;
                point.TemperatureCelsius           = temperatureRaw;
                point.OutputRaw                    = outputRaw;
                point.OutputPercent                = ToPercentage(outputRaw);
                point.IsMonotonicWithPreviousPoint = IsFanControlCurvePointMonotonic(
                    previousTemperature,
                    previousOutput,
                    temperatureRaw,
                    outputRaw);

                previousTemperature = temperatureRaw;
                previousOutput      = outputRaw;
            }
        }

        /// <summary>
        /// Updates a cached percentage register.
        /// </summary>
        private static void UpdatePercentageRegister(MainboardFanControlRegister register, byte? raw)
        {
            register.RawValue     = raw;
            register.ValuePercent = ToPercentage(raw);
        }

        /// <summary>
        /// Updates a cached temperature register.
        /// </summary>
        private static void UpdateTemperatureRegister(MainboardFanControlRegister register, byte? raw)
        {
            register.RawValue     = raw;
            register.ValueCelsius = raw;
        }

        /// <summary>
        /// Converts an optional raw duty value to a percentage.
        /// </summary>
        private static double? ToPercentage(byte? raw)
        {
            return raw.HasValue
                 ? MainboardFanControlValueUtilities.ToPercentage(raw.Value)
                 : null;
        }

        /// <summary>
        /// Creates fan control channel.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="currentDuty">The current duty used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns>A new fan control channel instance.</returns>
        private static MainboardFanControlChannel CreateFanControlChannel(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            FanControlDescriptor descriptor,
            byte? currentDuty,
            MainboardFanControlMode mode)
        {
            // Capture related registers together so the returned channel describes one coherent controller state.
            var targetTemperatureRaw   = TryReadRuntimeRegister(access, chip.Index, descriptor.TargetTemperatureRegister  );
            var criticalTemperatureRaw = TryReadRuntimeRegister(access, chip.Index, descriptor.CriticalTemperatureRegister);
            var supportsCurvePoints    = SupportsFanControlCurvePointRegisters(chip.Identity.Chip);

            return new MainboardFanControlChannel
            {
                ChipIndex                   = chip.Index,
                Vendor                      = chip.Identity.Vendor,
                Chip                        = chip.Identity.Chip,
                VendorName                  = chip.Identity.VendorName,
                ChipName                    = chip.Identity.ChipName,
                ChannelID                   = descriptor.ChannelID,
                SensorID                    = descriptor.SensorID,
                Name                        = descriptor.Name,
                ControlFamily               = GetFanControlFamilyName(chip.Identity.Chip),
                ChannelIndex                = descriptor.ChannelIndex,
                CurrentDutyRegister         = descriptor.CurrentDutyRegister,
                ManualDutyRegister          = descriptor.ManualDutyRegister,
                ModeRegister                = descriptor.ModeRegister,
                TemperatureSourceRegister   = descriptor.TemperatureSourceRegister,
                TargetTemperatureRegister   = descriptor.TargetTemperatureRegister,
                StepUpTimeRegister          = descriptor.StepUpTimeRegister,
                StepDownTimeRegister        = descriptor.StepDownTimeRegister,
                StopOutputRegister          = descriptor.StopOutputRegister,
                StartOutputRegister         = descriptor.StartOutputRegister,
                StopTimeRegister            = descriptor.StopTimeRegister,
                CriticalTemperatureRegister = descriptor.CriticalTemperatureRegister,
                CurrentDutyRaw              = currentDuty,
                CurrentDutyPercent          = currentDuty.HasValue
                    ? MainboardFanControlValueUtilities.ToPercentage(currentDuty.Value)
                    : null,
                TemperatureSourceRaw        = TryReadRuntimeRegister(access, chip.Index, descriptor.TemperatureSourceRegister),
                TemperatureSourceName       = DecodeTemperatureSourceName(TryReadRuntimeRegister(access, chip.Index, descriptor.TemperatureSourceRegister)),
                TargetTemperatureRaw        = targetTemperatureRaw,
                TargetTemperatureCelsius    = targetTemperatureRaw,
                StepUpTimeRaw               = TryReadRuntimeRegister(access, chip.Index, descriptor.StepUpTimeRegister),
                StepDownTimeRaw             = TryReadRuntimeRegister(access, chip.Index, descriptor.StepDownTimeRegister),
                StopOutputRaw               = TryReadRuntimeRegister(access, chip.Index, descriptor.StopOutputRegister),
                StartOutputRaw              = TryReadRuntimeRegister(access, chip.Index, descriptor.StartOutputRegister),
                StopTimeRaw                 = TryReadRuntimeRegister(access, chip.Index, descriptor.StopTimeRegister),
                CriticalTemperatureRaw      = criticalTemperatureRaw,
                CriticalTemperatureCelsius  = criticalTemperatureRaw,
                Registers                   = CreateFanControlRegisters(access, chip.Index, descriptor),

                // Older variants share the base channel layout but have no programmable curve register bank.
                CurvePoints                 = supportsCurvePoints ? CreateFanControlCurvePoints(access, chip.Index, descriptor) : Array.Empty<MainboardFanControlCurvePoint>(),
                CurrentMode                 = mode,
                SupportedModes              = GetSupportedFanControlModes(chip.Identity.Chip),
                CanSetManualDuty            = true,
                CanSetAutomaticMode         = true,
                CanSetCurvePoints           = supportsCurvePoints,
                CanSetConfiguration         = supportsCurvePoints,
            };
        }

        /// <summary>
        /// Creates fan control registers.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>The newly created fan control registers entries.</returns>
        private static IReadOnlyList<MainboardFanControlRegister> CreateFanControlRegisters(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor)
        {
            var registers = new List<MainboardFanControlRegister>
            {
                CreateFanControlRegister(access, chipIndex, "Current duty"        , descriptor.CurrentDutyRegister        , canWrite: false, scaleAsPercent: true                         ),
                CreateFanControlRegister(access, chipIndex, "Manual duty"         , descriptor.ManualDutyRegister         , canWrite: true , scaleAsPercent: true                         ),
                CreateFanControlRegister(access, chipIndex, "Mode"                , descriptor.ModeRegister               , true , valueNameFactory: DecodeModeRegisterName     ),
                CreateFanControlRegister(access, chipIndex, "Temperature source"  , descriptor.TemperatureSourceRegister  , true , valueNameFactory: DecodeTemperatureSourceName),
                CreateFanControlRegister(access, chipIndex, "Target temperature"  , descriptor.TargetTemperatureRegister  , canWrite: true , scaleAsCelsius: true                         ),
                CreateFanControlRegister(access, chipIndex, "Step-up time"        , descriptor.StepUpTimeRegister         , true                                                ),
                CreateFanControlRegister(access, chipIndex, "Step-down time"      , descriptor.StepDownTimeRegister       , true                                                ),
                CreateFanControlRegister(access, chipIndex, "Stop output"         , descriptor.StopOutputRegister         , canWrite: true, scaleAsPercent: true                          ),
                CreateFanControlRegister(access, chipIndex, "Start output"        , descriptor.StartOutputRegister        , canWrite: true, scaleAsPercent: true                          ),
                CreateFanControlRegister(access, chipIndex, "Stop time"           , descriptor.StopTimeRegister           , true                                                ),
                CreateFanControlRegister(access, chipIndex, "Critical temperature", descriptor.CriticalTemperatureRegister, canWrite: true, scaleAsCelsius: true                          ),
            };

            if (descriptor.CurrentDutyRegister == descriptor.ManualDutyRegister)
            {
                registers.RemoveAt(1);
            }

            return registers;
        }

        /// <summary>
        /// Creates fan control register.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="canWrite">The can write used by the operation.</param>
        /// <param name="scaleAsPercent">The scale as percent used by the operation.</param>
        /// <param name="scaleAsCelsius">The scale as celsius used by the operation.</param>
        /// <param name="valueNameFactory">The value name factory used by the operation.</param>
        /// <returns>A new fan control register instance.</returns>
        private static MainboardFanControlRegister CreateFanControlRegister(
            IMainboardChipAccess access,
            uint chipIndex,
            string name,
            ushort register,
            bool canWrite,
            bool scaleAsPercent = false,
            bool scaleAsCelsius = false,
            Func<byte?, string> valueNameFactory = null)
        {
            var raw = TryReadRuntimeRegister(access, chipIndex, register);

            return new MainboardFanControlRegister
            {
                Name         = name,
                ValueName    = valueNameFactory?.Invoke(raw) ?? string.Empty,
                Register     = register,
                RawValue     = raw,
                ValuePercent = scaleAsPercent && raw.HasValue
                    ? MainboardFanControlValueUtilities.ToPercentage(raw.Value)
                    : (double?)null,
                ValueCelsius = scaleAsCelsius && raw.HasValue ? raw.Value : (double?)null,
                CanWrite     = canWrite,
            };
        }

        /// <summary>
        /// Creates fan control curve points.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>The newly created fan control curve points entries.</returns>
        private static IReadOnlyList<MainboardFanControlCurvePoint> CreateFanControlCurvePoints(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor)
        {
            var points       = new List<MainboardFanControlCurvePoint>(FanControlCurvePointCount);
            var baseRegister = descriptor.TemperatureSourceRegister;

            byte? previousTemperature = null;
            byte? previousOutput      = null;

            // Temperature and output tables occupy parallel register ranges rooted at the source register.
            for (int i = 0; i < FanControlCurvePointCount; ++i)
            {
                var temperatureRegister = (ushort)(baseRegister + FanControlCurveTemperatureOffset + i);
                var outputRegister      = (ushort)(baseRegister + FanControlCurveOutputOffset + i);
                var temperatureRaw      = TryReadRuntimeRegister(access, chipIndex, temperatureRegister);
                var outputRaw           = TryReadRuntimeRegister(access, chipIndex, outputRegister     );

                // Preserve monotonicity diagnostics so unsafe firmware curves are visible before any write.
                var monotonic           = IsFanControlCurvePointMonotonic(previousTemperature, previousOutput, temperatureRaw, outputRaw);

                points.Add(new MainboardFanControlCurvePoint
                {
                    PointIndex                   = i,
                    TemperatureRegister          = temperatureRegister,
                    OutputRegister               = outputRegister,
                    TemperatureRaw               = temperatureRaw,
                    TemperatureCelsius           = temperatureRaw,
                    OutputRaw                    = outputRaw,
                    OutputPercent                = outputRaw.HasValue
                        ? MainboardFanControlValueUtilities.ToPercentage(outputRaw.Value)
                        : (double?)null,
                    CanWrite                     = true,
                    IsMonotonicWithPreviousPoint = monotonic,
                });

                previousTemperature = temperatureRaw;
                previousOutput      = outputRaw;
            }

            return points;
        }

        /// <summary>
        /// Processes decode temperature source name for the Nuvoton NCT6795D fan control component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode temperature source name.</returns>
        private static string DecodeTemperatureSourceName(byte? raw)
        {
            if (!raw.HasValue)
            {
                return string.Empty;
            }

            var source = (byte)(raw.Value & 0x1F);

            foreach (var descriptor in s_temperatureSourceDescriptors)
            {
                if (descriptor.RawValue == source)
                {
                    return descriptor.Name;
                }
            }

            return $"Unknown 0x{source:X2}";
        }

        /// <summary>
        /// Processes decode mode register name for the Nuvoton NCT6795D fan control component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode mode register name.</returns>
        private static string DecodeModeRegisterName(byte? raw)
        {
            if (!raw.HasValue)
            {
                return string.Empty;
            }

            return DecodeFanControlMode(0, raw.Value).ToString();
        }

        /// <summary>
        /// Retrieves fan control family name.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan control family name.</returns>
        private static string GetFanControlFamilyName(MainboardChipModel chip)
        {
            if (SupportsSmartFanIVMode(chip))
            {
                return "NCT679x Smart Fan IV";
            }

            if (SupportsFanControlCurvePointRegisters(chip))
            {
                return "NCT677x/NCT679x Smart Fan III";
            }

            return "NCT67xx restricted";
        }

        /// <summary>
        /// Attempts to get fan control descriptor.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="descriptor">When this method returns, contains the descriptor result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetFanControlDescriptor(MainboardChipDevice chip, string channelID, out FanControlDescriptor descriptor)
        {
            var channelCount = GetFanControlChannelCount(chip.Identity.Chip);

            // Search the active channel subset for the descriptor matching the requested stable ID.
            for (int i = 0; i < channelCount && i < s_fanControlDescriptors.Length; ++i)
            {
                var candidate = s_fanControlDescriptors[i];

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
            var modeRegister = ReadRuntimeRegister(access, chipIndex, descriptor.ModeRegister);

            if (!modeRegister.HasValue)
            {
                return false;
            }

            modeRegister = (byte)(modeRegister.Value & FanControlModeLowNibbleMask);
            modeRegister |= (byte)(EncodeFanControlMode(mode) << FanControlModeShift);
            modeRegister &= (byte)(FanControlModeLowNibbleMask | FanControlModeMask);

            return WriteRuntimeRegister(access, chipIndex, descriptor.ModeRegister, modeRegister.Value);
        }

        /// <summary>
        /// Processes decode fan control mode for the Nuvoton NCT6795D fan control component.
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

            return mode switch
            {
                FanControlAutomaticTemperatureModeRegisterValue => MainboardFanControlMode.AutomaticTemperature,
                FanControlAutomaticSpeedModeRegisterValue       => MainboardFanControlMode.AutomaticSpeed,
                FanControlSmartFanIIIModeRegisterValue          => MainboardFanControlMode.SmartFanIII,
                FanControlSmartFanIVModeRegisterValue           => MainboardFanControlMode.SmartFanIV,
                _                                               => MainboardFanControlMode.Unknown,
            };
        }

        /// <summary>
        /// Retrieves supported fan control modes.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested supported fan control modes entries.</returns>
        private static IReadOnlyList<MainboardFanControlMode> GetSupportedFanControlModes(MainboardChipModel chip)
        {
            return SupportsSmartFanIVMode(chip) ? s_supportedFanControlModes : s_legacySupportedFanControlModes;
        }

        /// <summary>
        /// Determines whether supported fan control mode.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedFanControlMode(MainboardChipModel chip, MainboardFanControlMode mode)
        {
            foreach (var supportedMode in GetSupportedFanControlModes(chip))
            {
                if (supportedMode == mode)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Processes encode fan control mode for the Nuvoton NCT6795D fan control component.
        /// </summary>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns>The value produced by encode fan control mode.</returns>
        private static byte EncodeFanControlMode(MainboardFanControlMode mode)
        {
            return mode switch
            {
                MainboardFanControlMode.ManualDuty           => FanControlManualModeRegisterValue,
                MainboardFanControlMode.Off                  => FanControlManualModeRegisterValue,
                MainboardFanControlMode.AutomaticTemperature => FanControlAutomaticTemperatureModeRegisterValue,
                MainboardFanControlMode.AutomaticSpeed       => FanControlAutomaticSpeedModeRegisterValue,
                MainboardFanControlMode.SmartFanIII          => FanControlSmartFanIIIModeRegisterValue,
                MainboardFanControlMode.SmartFanIV           => FanControlSmartFanIVModeRegisterValue,
                _                                            => FanControlAutomaticTemperatureModeRegisterValue,
            };
        }

        /// <summary>
        /// Attempts to create validated fan control configuration.
        /// </summary>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <param name="values">When this method returns, contains the values result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryCreateValidatedFanControlConfiguration(
            MainboardFanControlConfiguration configuration,
            out FanControlConfigurationValues values)
        {
            // Prefer explicitly supplied raw values, otherwise convert public temperatures and
            // percentages. Reject the whole configuration if any optional pair is inconsistent.
            values = new FanControlConfigurationValues();

            if (configuration.TemperatureSourceRaw.HasValue)
            {
                values.TemperatureSourceRaw = configuration.TemperatureSourceRaw.Value;
            }

            if (!TryGetOptionalTemperature(configuration.TargetTemperatureRaw  , configuration.TargetTemperatureCelsius  , out values.TargetTemperatureRaw  )
             || !TryGetOptionalTemperature(configuration.CriticalTemperatureRaw, configuration.CriticalTemperatureCelsius, out values.CriticalTemperatureRaw)
             || !TryGetOptionalOutput     (configuration.StopOutputRaw         , configuration.StopOutputPercent         , out values.StopOutputRaw         )
             || !TryGetOptionalOutput     (configuration.StartOutputRaw        , configuration.StartOutputPercent        , out values.StartOutputRaw        ))
            {
                return false;
            }

            values.StepUpTimeRaw   = configuration.StepUpTimeRaw;
            values.StepDownTimeRaw = configuration.StepDownTimeRaw;
            values.StopTimeRaw     = configuration.StopTimeRaw;

            if (values.StopOutputRaw.HasValue && values.StartOutputRaw.HasValue
             && values.StopOutputRaw.Value > values.StartOutputRaw.Value)
            {
                return false;
            }

            return values.HasAnyValue;
        }

        /// <summary>
        /// Attempts to get optional temperature.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="celsius">The celsius used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetOptionalTemperature(byte? raw, double? celsius, out byte? value)
        {
            value = null;

            if (raw.HasValue)
            {
                value = raw.Value;
            }
            else if (celsius.HasValue)
            {
                if (celsius.Value < 0.0 || celsius.Value > MaximumCurveTemperatureRawValue)
                {
                    return false;
                }

                value = (byte)Math.Round(celsius.Value);
            }

            return !value.HasValue || value.Value <= MaximumCurveTemperatureRawValue;
        }

        /// <summary>
        /// Attempts to get optional output.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="percent">The percent used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetOptionalOutput(byte? raw, double? percent, out byte? value)
        {
            value = null;

            if (raw.HasValue)
            {
                value = raw.Value;

                return true;
            }

            if (!percent.HasValue)
            {
                return true;
            }

            if (percent.Value < 0.0 || percent.Value > 100.0)
            {
                return false;
            }

            value = MainboardFanControlValueUtilities.FromPercentage(percent.Value);

            return true;
        }

        /// <summary>
        /// Writes fan control configuration to the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>Whether every requested register was written.</returns>
        private static bool WriteFanControlConfiguration(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            FanControlConfigurationValues values)
        {
            return WriteOptionalRuntimeRegister(access, chipIndex, descriptor.TemperatureSourceRegister  , values.TemperatureSourceRaw  )
                && WriteOptionalRuntimeRegister(access, chipIndex, descriptor.TargetTemperatureRegister  , values.TargetTemperatureRaw  )
                && WriteOptionalRuntimeRegister(access, chipIndex, descriptor.StepUpTimeRegister         , values.StepUpTimeRaw         )
                && WriteOptionalRuntimeRegister(access, chipIndex, descriptor.StepDownTimeRegister       , values.StepDownTimeRaw       )
                && WriteOptionalRuntimeRegister(access, chipIndex, descriptor.StopOutputRegister         , values.StopOutputRaw         )
                && WriteOptionalRuntimeRegister(access, chipIndex, descriptor.StartOutputRegister        , values.StartOutputRaw        )
                && WriteOptionalRuntimeRegister(access, chipIndex, descriptor.StopTimeRegister           , values.StopTimeRaw           )
                && WriteOptionalRuntimeRegister(access, chipIndex, descriptor.CriticalTemperatureRegister, values.CriticalTemperatureRaw);
        }

        /// <summary>
        /// Writes optional runtime register to the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns>Whether the optional register was skipped or written successfully.</returns>
        private static bool WriteOptionalRuntimeRegister(IMainboardChipAccess access, uint chipIndex, ushort register, byte? value)
        {
            return !value.HasValue || WriteRuntimeRegister(access, chipIndex, register, value.Value);
        }

        /// <summary>
        /// Attempts to create validated fan control curve.
        /// </summary>
        /// <param name="points">The points used by the operation.</param>
        /// <param name="temperatures">When this method returns, contains the temperatures result.</param>
        /// <param name="outputs">When this method returns, contains the outputs result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryCreateValidatedFanControlCurve(
            IReadOnlyList<MainboardFanControlCurvePoint> points,
            out byte[] temperatures,
            out byte[] outputs)
        {
            // Normalize and validate every curve point before any register is written, leaving the existing controller state intact on invalid input.
            temperatures = Array.Empty<byte>();
            outputs      = Array.Empty<byte>();

            if (points == null || points.Count != FanControlCurvePointCount)
            {
                return false;
            }

            var  temperatureValues   = new byte[FanControlCurvePointCount];
            var  outputValues        = new byte[FanControlCurvePointCount];
            byte previousTemperature = 0;
            byte previousOutput      = 0;

            // Validate and normalize every temperature/output pair before any curve register is written.
            for (int i = 0; i < FanControlCurvePointCount; ++i)
            {
                var point = points[i];

                if (point == null || point.PointIndex != i
                 || !TryGetCurvePointTemperature(point, out var temperature)
                 || !TryGetCurvePointOutput     (point, out var output     ))
                {
                    return false;
                }

                if (i > 0 && (temperature < previousTemperature || output < previousOutput))
                {
                    return false;
                }

                temperatureValues[i] = temperature;
                outputValues[i]      = output;
                previousTemperature  = temperature;
                previousOutput       = output;
            }

            temperatures = temperatureValues;
            outputs      = outputValues;

            return true;
        }

        /// <summary>
        /// Attempts to get curve point temperature.
        /// </summary>
        /// <param name="point">The point used by the operation.</param>
        /// <param name="temperature">When this method returns, contains the temperature result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetCurvePointTemperature(MainboardFanControlCurvePoint point, out byte temperature)
        {
            if (point.TemperatureRaw.HasValue)
            {
                temperature = point.TemperatureRaw.Value;
            }
            else if (point.TemperatureCelsius.HasValue)
            {
                temperature = (byte)Math.Round(point.TemperatureCelsius.Value);
            }
            else
            {
                temperature = 0;

                return false;
            }

            return temperature <= MaximumCurveTemperatureRawValue;
        }

        /// <summary>
        /// Attempts to get curve point output.
        /// </summary>
        /// <param name="point">The point used by the operation.</param>
        /// <param name="output">When this method returns, contains the output result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetCurvePointOutput(MainboardFanControlCurvePoint point, out byte output)
        {
            if (point.OutputRaw.HasValue)
            {
                output = point.OutputRaw.Value;

                return true;
            }

            if (point.OutputPercent.HasValue)
            {
                var percent = MathEx.Clamp(point.OutputPercent.Value, 0.0, 100.0);

                output = MainboardFanControlValueUtilities.FromPercentage(percent);

                return true;
            }

            output = 0;

            return false;
        }

        /// <summary>
        /// Determines whether fan control curve point monotonic.
        /// </summary>
        /// <param name="previousTemperature">The previous temperature used by the operation.</param>
        /// <param name="previousOutput">The previous output used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsFanControlCurvePointMonotonic(byte? previousTemperature, byte? previousOutput, byte? temperature, byte? output)
        {
            if (!previousTemperature.HasValue || !previousOutput.HasValue || !temperature.HasValue || !output.HasValue)
            {
                return true;
            }

            return temperature.Value >= previousTemperature.Value && output.Value >= previousOutput.Value;
        }

        /// <summary>
        /// Writes fan control curve to the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="temperatures">The temperatures used by the operation.</param>
        /// <param name="outputs">The outputs used by the operation.</param>
        /// <returns>Whether every curve point was written.</returns>
        private static bool WriteFanControlCurve(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            IReadOnlyList<byte> temperatures,
            IReadOnlyList<byte> outputs)
        {
            for (int i = 0; i < FanControlCurvePointCount; ++i)
            {
                if (!WriteFanControlCurvePoint(access, chipIndex, descriptor, i, temperatures[i], outputs[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Writes fan control curve point to the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="pointIndex">The point index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <returns>Whether both point registers were written.</returns>
        private static bool WriteFanControlCurvePoint(
            IMainboardChipAccess access,
            uint chipIndex,
            FanControlDescriptor descriptor,
            int pointIndex,
            byte temperature,
            byte output)
        {
            var temperatureRegister = (ushort)(descriptor.TemperatureSourceRegister + FanControlCurveTemperatureOffset + pointIndex);
            var outputRegister      = (ushort)(descriptor.TemperatureSourceRegister + FanControlCurveOutputOffset      + pointIndex);

            return WriteRuntimeRegister(access, chipIndex, temperatureRegister, temperature)
                && WriteRuntimeRegister(access, chipIndex, outputRegister, output);
        }

        /// <summary>
        /// Determines whether SMART fan IV mode.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsSmartFanIVMode(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.NuvotonNCT6791D:
                case MainboardChipModel.NuvotonNCT6792D:
                case MainboardChipModel.NuvotonNCT6792DA:
                case MainboardChipModel.NuvotonNCT6793D:
                case MainboardChipModel.NuvotonNCT6795D:
                case MainboardChipModel.NuvotonNCT6796D:
                case MainboardChipModel.NuvotonNCT6796DR:
                case MainboardChipModel.NuvotonNCT6796DS:
                case MainboardChipModel.NuvotonNCT6797D:
                case MainboardChipModel.NuvotonNCT6798D:
                case MainboardChipModel.NuvotonNCT6799D:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Determines whether fan control curve point registers.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsFanControlCurvePointRegisters(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.NuvotonNCT6776F:
                case MainboardChipModel.NuvotonNCT6779D:
                case MainboardChipModel.NuvotonNCT6791D:
                case MainboardChipModel.NuvotonNCT6792D:
                case MainboardChipModel.NuvotonNCT6792DA:
                case MainboardChipModel.NuvotonNCT6793D:
                case MainboardChipModel.NuvotonNCT6795D:
                case MainboardChipModel.NuvotonNCT6796D:
                case MainboardChipModel.NuvotonNCT6796DR:
                case MainboardChipModel.NuvotonNCT6796DS:
                case MainboardChipModel.NuvotonNCT6797D:
                case MainboardChipModel.NuvotonNCT6798D:
                case MainboardChipModel.NuvotonNCT6799D:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Retrieves default automatic fan control mode.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested default automatic fan control mode.</returns>
        private static MainboardFanControlMode GetDefaultAutomaticFanControlMode(MainboardChipModel chip)
        {
            if (SupportsSmartFanIVMode(chip))
            {
                return MainboardFanControlMode.SmartFanIV;
            }

            if (SupportsFanControlCurvePointRegisters(chip))
            {
                return MainboardFanControlMode.SmartFanIII;
            }

            return MainboardFanControlMode.AutomaticTemperature;
        }

        /// <summary>
        /// Determines whether NCT67xx fan control registers.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsNct67xxFanControlRegisters(MainboardChipModel chip)
        {
            return SupportsFanControlCurvePointRegisters(chip);
        }

        /// <summary>
        /// Retrieves fan control channel count.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan control channel count.</returns>
        private static int GetFanControlChannelCount(MainboardChipModel chip)
        {
            return chip switch
            {
                MainboardChipModel.NuvotonNCT6776F  => 3,
                MainboardChipModel.NuvotonNCT6779D  => 5,
                MainboardChipModel.NuvotonNCT6791D  => 6,
                MainboardChipModel.NuvotonNCT6792D  => 6,
                MainboardChipModel.NuvotonNCT6792DA => 6,
                MainboardChipModel.NuvotonNCT6793D  => 6,
                MainboardChipModel.NuvotonNCT6795D  => 6,
                _                                   => MaximumFanControlChannelCount,
            };
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents one allocation-free snapshot of a channel's unique live registers.
        /// </summary>
        readonly struct FanControlStateSnapshot
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanControlStateSnapshot"/> struct.
            /// </summary>
            public FanControlStateSnapshot(
                byte? currentDuty,
                byte? manualDuty,
                byte? mode,
                byte? temperatureSource,
                byte? targetTemperature,
                byte? stepUpTime,
                byte? stepDownTime,
                byte? stopOutput,
                byte? startOutput,
                byte? stopTime,
                byte? criticalTemperature)
            {
                CurrentDuty         = currentDuty;
                ManualDuty          = manualDuty;
                Mode                = mode;
                TemperatureSource   = temperatureSource;
                TargetTemperature   = targetTemperature;
                StepUpTime          = stepUpTime;
                StepDownTime        = stepDownTime;
                StopOutput          = stopOutput;
                StartOutput         = startOutput;
                StopTime            = stopTime;
                CriticalTemperature = criticalTemperature;
            }

            #endregion

            #region Properties

            public byte? CurrentDuty { get; }

            public byte? ManualDuty { get; }

            public byte? Mode { get; }

            public byte? TemperatureSource { get; }

            public byte? TargetTemperature { get; }

            public byte? StepUpTime { get; }

            public byte? StepDownTime { get; }

            public byte? StopOutput { get; }

            public byte? StartOutput { get; }

            public byte? StopTime { get; }

            public byte? CriticalTemperature { get; }

            #endregion
        }

        /// <summary>
        /// Represents fan control configuration values data.
        /// </summary>
        struct FanControlConfigurationValues
        {
            #region Fields

            /// <summary>
            /// Carries the temperature source raw value exchanged with the native API.
            /// </summary>
            public byte? TemperatureSourceRaw;

            /// <summary>
            /// Carries the target temperature raw value exchanged with the native API.
            /// </summary>
            public byte? TargetTemperatureRaw;

            /// <summary>
            /// Carries the step up time raw value exchanged with the native API.
            /// </summary>
            public byte? StepUpTimeRaw;

            /// <summary>
            /// Carries the step down time raw value exchanged with the native API.
            /// </summary>
            public byte? StepDownTimeRaw;

            /// <summary>
            /// Carries the stop output raw value exchanged with the native API.
            /// </summary>
            public byte? StopOutputRaw;

            /// <summary>
            /// Carries the start output raw value exchanged with the native API.
            /// </summary>
            public byte? StartOutputRaw;

            /// <summary>
            /// Carries the stop time raw value exchanged with the native API.
            /// </summary>
            public byte? StopTimeRaw;

            /// <summary>
            /// Carries the critical temperature raw value exchanged with the native API.
            /// </summary>
            public byte? CriticalTemperatureRaw;

            #endregion

            #region Properties

            /// <summary>
            /// Gets a value indicating whether this instance has any value.
            /// </summary>
            public bool HasAnyValue =>
                TemperatureSourceRaw.HasValue
             || TargetTemperatureRaw.HasValue
             || StepUpTimeRaw.HasValue
             || StepDownTimeRaw.HasValue
             || StopOutputRaw.HasValue
             || StartOutputRaw.HasValue
             || StopTimeRaw.HasValue
             || CriticalTemperatureRaw.HasValue;

            #endregion
        }

        /// <summary>
        /// Represents fan control temperature source descriptor data.
        /// </summary>
        readonly struct FanControlTemperatureSourceDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanControlTemperatureSourceDescriptor"/> class.
            /// </summary>
            /// <param name="rawValue">The raw value used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            public FanControlTemperatureSourceDescriptor(byte rawValue, string name)
            {
                RawValue = rawValue;
                Name     = name;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the raw value.
            /// </summary>
            public byte RawValue { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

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
            /// <param name="temperatureSourceRegister">The temperature source register used by the operation.</param>
            /// <param name="targetTemperatureRegister">The target temperature register used by the operation.</param>
            /// <param name="stepUpTimeRegister">The step up time register used by the operation.</param>
            /// <param name="stepDownTimeRegister">The step down time register used by the operation.</param>
            /// <param name="stopOutputRegister">The stop output register used by the operation.</param>
            /// <param name="startOutputRegister">The start output register used by the operation.</param>
            /// <param name="stopTimeRegister">The stop time register used by the operation.</param>
            /// <param name="criticalTemperatureRegister">
            /// The critical temperature register used by the operation.
            /// </param>
            public FanControlDescriptor(
                int channelIndex,
                string channelID,
                string sensorID,
                string name,
                ushort currentDutyRegister,
                ushort manualDutyRegister,
                ushort modeRegister,
                ushort temperatureSourceRegister,
                ushort targetTemperatureRegister,
                ushort stepUpTimeRegister,
                ushort stepDownTimeRegister,
                ushort stopOutputRegister,
                ushort startOutputRegister,
                ushort stopTimeRegister,
                ushort criticalTemperatureRegister)
            {
                ChannelIndex                = channelIndex;
                ChannelID                   = channelID;
                SensorID                    = sensorID;
                Name                        = name;
                CurrentDutyRegister         = currentDutyRegister;
                ManualDutyRegister          = manualDutyRegister;
                ModeRegister                = modeRegister;
                TemperatureSourceRegister   = temperatureSourceRegister;
                TargetTemperatureRegister   = targetTemperatureRegister;
                StepUpTimeRegister          = stepUpTimeRegister;
                StepDownTimeRegister        = stepDownTimeRegister;
                StopOutputRegister          = stopOutputRegister;
                StartOutputRegister         = startOutputRegister;
                StopTimeRegister            = stopTimeRegister;
                CriticalTemperatureRegister = criticalTemperatureRegister;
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
            /// Gets the temperature source register.
            /// </summary>
            public ushort TemperatureSourceRegister { get; }

            /// <summary>
            /// Gets the target temperature register.
            /// </summary>
            public ushort TargetTemperatureRegister { get; }

            /// <summary>
            /// Gets the step up time register.
            /// </summary>
            public ushort StepUpTimeRegister { get; }

            /// <summary>
            /// Gets the step down time register.
            /// </summary>
            public ushort StepDownTimeRegister { get; }

            /// <summary>
            /// Gets the stop output register.
            /// </summary>
            public ushort StopOutputRegister { get; }

            /// <summary>
            /// Gets the start output register.
            /// </summary>
            public ushort StartOutputRegister { get; }

            /// <summary>
            /// Gets the stop time register.
            /// </summary>
            public ushort StopTimeRegister { get; }

            /// <summary>
            /// Gets the critical temperature register.
            /// </summary>
            public ushort CriticalTemperatureRegister { get; }

            #endregion
        }

        #endregion
    }
}
