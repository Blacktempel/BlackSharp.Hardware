// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.SuperIO.Provider.SuperIOHardwareProvider>;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides Fintek sensor services to the hardware monitoring pipeline.
    /// </summary>
    public class FintekSensorProvider : ISuperIOSensorProvider
    {
        #region Fields

        /// <summary>
        /// Defines the fixed voltage register base value used by this component.
        /// </summary>
        private const int    VoltageRegisterBase                = 0x20;

        /// <summary>
        /// Defines the expected size of standard voltage count.
        /// </summary>
        private const int    StandardVoltageCount               = 9;

        /// <summary>
        /// Defines the expected size of F 71858 voltage count.
        /// </summary>
        private const int    F71858VoltageCount                 = 3;

        /// <summary>
        /// Defines the fixed voltage step value used by this component.
        /// </summary>
        private const double VoltageStep                        = 0.008;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const double FanClock                           = 1500000.0;

        /// <summary>
        /// Identifies the hardware register used for temperature configuration register.
        /// </summary>
        private const byte   TemperatureConfigurationRegister   = 0x69;

        /// <summary>
        /// Defines the fixed invalid F 71858 temperature high value 1 value used by this component.
        /// </summary>
        private const byte   InvalidF71858TemperatureHighValue1 = 0xBB;

        /// <summary>
        /// Defines the fixed invalid F 71858 temperature high value 2 value used by this component.
        /// </summary>
        private const byte   InvalidF71858TemperatureHighValue2 = 0xCC;

        /// <summary>
        /// Stores the known temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_temperatureDescriptors =
        {
            new(1, 0x72),
            new(2, 0x74),
            new(3, 0x76),
        };

        /// <summary>
        /// Stores the known f 71808 E temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_f71808ETemperatureDescriptors =
        {
            new(1, 0x72),
            new(2, 0x74),
        };

        /// <summary>
        /// Stores the known f 71858 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_f71858TemperatureDescriptors =
        {
            new(1, 0x70),
            new(2, 0x72),
            new(3, 0x74),
        };

        /// <summary>
        /// Stores the known three fan descriptors entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_threeFanDescriptors =
        {
            new(1, 0xA0),
            new(2, 0xB0),
            new(3, 0xC0),
        };

        /// <summary>
        /// Stores the known four fan descriptors entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_fourFanDescriptors =
        {
            new(1, 0xA0),
            new(2, 0xB0),
            new(3, 0xC0),
            new(4, 0xD0),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Vendor == MainboardChipVendor.Fintek;
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            ReadVoltages(access, chip, readings, GetVoltageCount(chip.Identity.Chip));

            ReadTemperatures(access, chip, readings, GetTemperatureDescriptors(chip.Identity.Chip));

            ReadFans(access, chip, readings, GetFanDescriptors(chip.Identity.Chip));

            if (readings.Count == 0)
            {
                HardwareLog.Warn(
                    $"Fintek sensor provider returned no readings for chip #{chip.Index} ({chip.Identity.ChipName}). " +
                    $"Base=0x{chip.Info.BaseAddress:X4}, runtime=0x{chip.Info.RuntimeIndexPort:X4}/0x{chip.Info.RuntimeDataPort:X4}, " +
                    $"LDN=0x{chip.Info.LogicalDeviceNumber:X2}, access={chip.Info.AccessKind}, flags=0x{(uint)chip.Info.Flags:X8}.");
            }

            return readings;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves voltage count.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested voltage count.</returns>
        private static int GetVoltageCount(MainboardChipModel chip)
        {
            return chip == MainboardChipModel.FintekF71858 ? F71858VoltageCount : StandardVoltageCount;
        }

        /// <summary>
        /// Retrieves temperature descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested temperature descriptors entries.</returns>
        private static IReadOnlyList<TemperatureDescriptor> GetTemperatureDescriptors(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.FintekF71808E:
                    return s_f71808ETemperatureDescriptors;
                case MainboardChipModel.FintekF71858:
                    return s_f71858TemperatureDescriptors;
                default:
                    return s_temperatureDescriptors;
            }
        }

        /// <summary>
        /// Retrieves fan descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan descriptors entries.</returns>
        private static IReadOnlyList<FanDescriptor> GetFanDescriptors(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.FintekF71882F71883:
                case MainboardChipModel.FintekF71858:
                    return s_fourFanDescriptors;
                default:
                    return s_threeFanDescriptors;
            }
        }

        /// <summary>
        /// Reads voltages from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        private static void ReadVoltages(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            List<MainboardSensorReading> readings,
            int count)
        {
            // Read and scale every Fintek voltage input supported by the selected register layout.
            for (int i = 0; i < count; ++i)
            {
                try
                {
                    var register  = (ushort)(VoltageRegisterBase + i);
                    var raw       = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chip.Index, register);

                    if (!raw.HasValue)
                    {
                        continue;
                    }

                    double? value = raw == 0 || raw == 0xFF ? null : raw * VoltageStep;

                    readings.Add(MainboardSensorReading.Create(
                        chip,
                        MainboardSensorType.Voltage,
                        $"FINTEK.VIN{i}",
                        $"VIN{i}",
                        register,
                        raw.Value,
                        value,
                        HardwareUnits.Volts));
                }
                catch (Exception ex)
                {
                    HardwareLog.Trace(
                        $"Fintek voltage read failed: chip=#{chip.Index}, register=0x{VoltageRegisterBase + i:X2}, " +
                        $"exception={ex.GetType().Name}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Reads temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void ReadTemperatures(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            List<MainboardSensorReading> readings,
            IReadOnlyList<TemperatureDescriptor> descriptors)
        {
            // F71858 uses a packed two-byte format handled separately; other Fintek families expose
            // signed whole-degree bytes per channel.
            if (chip.Identity.Chip == MainboardChipModel.FintekF71858)
            {
                ReadF71858Temperatures(access, chip, readings, descriptors);

                return;
            }

            // Decode every standard Fintek temperature descriptor and its source-selection state.
            foreach (var descriptor in descriptors)
            {
                try
                {
                    var raw = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chip.Index, descriptor.Register);

                    if (!raw.HasValue)
                    {
                        continue;
                    }

                    double? value = IsValidSignedByteTemperature(raw.Value)
                        ? unchecked((sbyte)raw.Value)
                        : null;

                    readings.Add(MainboardSensorReading.Create(
                        chip,
                        MainboardSensorType.Temperature,
                        $"FINTEK.TEMP{descriptor.Index}",
                        $"Temperature #{descriptor.Index}",
                        descriptor.Register,
                        raw.Value,
                        value,
                        HardwareUnits.Celsius));
                }
                catch (Exception ex)
                {
                    HardwareLog.Trace(
                        $"Fintek temperature read failed: chip=#{chip.Index}, register=0x{descriptor.Register:X2}, " +
                        $"exception={ex.GetType().Name}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Reads F71858 temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void ReadF71858Temperatures(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            List<MainboardSensorReading> readings,
            IReadOnlyList<TemperatureDescriptor> descriptors)
        {
            try
            {
                // Table mode moves the sign/high-order bit between two locations in the packed
                // temperature word, so it must be sampled before decoding any channel.
                var tableMode = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chip.Index, TemperatureConfigurationRegister) & 0x03;

                if (!tableMode.HasValue)
                {
                    return;
                }

                // Decode every F71858-specific temperature channel from its paired registers.
                foreach (var descriptor in descriptors)
                {
                    var high = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chip.Index, descriptor.Register);

                    var low = MainboardChipAccessUtilities.ReadRuntimeRegister(
                        access,
                        chip.Index,
                        (ushort)(descriptor.Register + 1));

                    if (!high.HasValue || !low.HasValue)
                    {
                        continue;
                    }

                    var     raw   = (uint)((high.Value << 8) | low.Value);
                    double? value = null;

                    if (high != InvalidF71858TemperatureHighValue1 && high != InvalidF71858TemperatureHighValue2)
                    {
                        // Reassemble the controller's sparse fixed-point bits into a signed Q7 value.
                        int bits = 0;

                        if (tableMode == 2)
                        {
                            bits = (high.Value & 0x80) << 8;
                        }
                        else if (tableMode == 3)
                        {
                            bits = (low.Value & 0x01) << 15;
                        }

                        bits |= high.Value << 7;
                        bits |= (low.Value & 0xE0) >> 1;

                        value = unchecked((short)(bits & 0xFFF0)) / 128.0;
                    }

                    readings.Add(MainboardSensorReading.Create(
                        chip,
                        MainboardSensorType.Temperature,
                        $"FINTEK.TEMP{descriptor.Index}",
                        $"Temperature #{descriptor.Index}",
                        descriptor.Register,
                        raw,
                        value,
                        HardwareUnits.Celsius));
                }
            }
            catch (Exception ex)
            {
                HardwareLog.Trace(
                    $"Fintek F71858 temperature read failed: chip=#{chip.Index}, " +
                    $"exception={ex.GetType().Name}: {ex.Message}");
            }
        }

        /// <summary>
        /// Reads fans from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void ReadFans(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            List<MainboardSensorReading> readings,
            IReadOnlyList<FanDescriptor> descriptors)
        {
            // Read every Fintek fan counter and convert valid raw values into revolutions per minute.
            foreach (var descriptor in descriptors)
            {
                try
                {
                    // The 12-bit tachometer count is inversely proportional to fan speed; its
                    // saturated value represents a stopped fan rather than an extreme RPM.
                    var high = MainboardChipAccessUtilities.ReadRuntimeRegister(access, chip.Index, descriptor.Register);

                    var low = MainboardChipAccessUtilities.ReadRuntimeRegister(
                        access,
                        chip.Index,
                        (ushort)(descriptor.Register + 1));

                    if (!high.HasValue || !low.HasValue)
                    {
                        continue;
                    }

                    var     raw = (uint)((high.Value << 8) | low.Value);
                    double? rpm = null;

                    if (raw > 0 && raw < 0x0FFF)
                    {
                        rpm = FanClock / raw;
                    }
                    else if (raw >= 0x0FFF)
                    {
                        rpm = 0;
                    }

                    readings.Add(MainboardSensorReading.Create(
                        chip,
                        MainboardSensorType.Fan,
                        $"FINTEK.FAN{descriptor.Index}",
                        $"Fan #{descriptor.Index}",
                        descriptor.Register,
                        raw,
                        rpm,
                        HardwareUnits.RevolutionsPerMinute));
                }
                catch (Exception ex)
                {
                    HardwareLog.Trace(
                        $"Fintek fan read failed: chip=#{chip.Index}, register=0x{descriptor.Register:X2}, " +
                        $"exception={ex.GetType().Name}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Determines whether valid signed byte temperature.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidSignedByteTemperature(byte raw)
        {
            return raw > 0 && raw < sbyte.MaxValue;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents temperature descriptor data.
        /// </summary>
        readonly struct TemperatureDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TemperatureDescriptor"/> class.
            /// </summary>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            public TemperatureDescriptor(int index, ushort register)
            {
                Index    = index;
                Register = register;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the index.
            /// </summary>
            public int Index { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public ushort Register { get; }

            #endregion
        }

        /// <summary>
        /// Represents fan descriptor data.
        /// </summary>
        readonly struct FanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanDescriptor"/> class.
            /// </summary>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            public FanDescriptor(int index, ushort register)
            {
                Index    = index;
                Register = register;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the index.
            /// </summary>
            public int Index { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public ushort Register { get; }

            #endregion
        }

        #endregion
    }
}
