// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides a base implementation for Nuvoton sensor provider.
    /// </summary>
    public abstract class NuvotonSensorProviderBase : ISuperIOSensorProvider
    {
        #region Fields

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        protected const double FanCounterClock          = 1350000.0;

        /// <summary>
        /// Identifies the hardware register used for water flow counter register.
        /// </summary>
        protected const ushort WaterFlowCounterRegister = 0x850;

        /// <summary>
        /// Defines the fixed water flow raw divisor value used by this component.
        /// </summary>
        private const double WaterFlowRawDivisor          = 98.0;

        /// <summary>
        /// Defines the bit shift applied when decoding water flow high shift.
        /// </summary>
        private const int    WaterFlowHighShift           = 5;

        /// <summary>
        /// Defines the bit shift applied when decoding water flow low shift.
        /// </summary>
        private const int    WaterFlowLowShift            = 3;

        /// <summary>
        /// Defines the fixed invalid water flow counter value value used by this component.
        /// </summary>
        private const ushort InvalidWaterFlowCounterValue = 0x1FFF;

        /// <summary>
        /// Defines the fixed invalid voltage raw value value used by this component.
        /// </summary>
        const byte InvalidVoltageRawValue                  = 0x00;

        /// <summary>
        /// Defines the fixed invalid open temperature raw value value used by this component.
        /// </summary>
        const byte InvalidOpenTemperatureRawValue          = 0x00;

        /// <summary>
        /// Defines the fixed invalid positive temperature raw value start value used by this component.
        /// </summary>
        const byte InvalidPositiveTemperatureRawValueStart = 0x7E;

        /// <summary>
        /// Defines the fixed invalid positive temperature raw value end value used by this component.
        /// </summary>
        const byte InvalidPositiveTemperatureRawValueEnd   = 0x80;

        /// <summary>
        /// Defines the fixed invalid legacy temperature raw value value used by this component.
        /// </summary>
        const byte InvalidLegacyTemperatureRawValue        = 0xA0;

        #endregion

        #region Public

        /// <inheritdoc/>
        public abstract bool Supports(MainboardChipDevice chip);

        /// <inheritdoc/>
        public abstract IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip);

        #endregion

        #region Protected

        /// <summary>
        /// Reads runtime register from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The runtime register value read from the underlying device or platform.</returns>
        protected static byte? ReadRuntimeRegister(IMainboardChipAccess access, uint chipIndex, ushort register)
        {
            return access.TryReadRegister(
                chipIndex,
                MainboardChipRegisterSpace.Runtime,
                (byte)(register & 0xFF),
                (byte)(register >> 8),
                MainboardChipRegisterAccessFlags.None,
                out var value,
                out _)
                    ? value
                    : null;
        }

        /// <summary>
        /// Attempts to read runtime register.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The value produced by try read runtime register.</returns>
        protected static byte? TryReadRuntimeRegister(IMainboardChipAccess access, uint chipIndex, ushort register)
        {
            return ReadRuntimeRegister(access, chipIndex, register);
        }

        /// <summary>
        /// Writes runtime register to the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        protected static bool WriteRuntimeRegister(IMainboardChipAccess access, uint chipIndex, ushort register, byte value)
        {
            return access.TryWriteRegister(
                chipIndex,
                MainboardChipRegisterSpace.Runtime,
                (byte)(register & 0xFF),
                value,
                (byte)(register >> 8),
                MainboardChipRegisterAccessFlags.None,
                out _);
        }

        /// <summary>
        /// Reads runtime word from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The runtime word value read from the underlying device or platform.</returns>
        protected static ushort? ReadRuntimeWord(IMainboardChipAccess access, uint chipIndex, ushort register)
        {
            var high = ReadRuntimeRegister(access, chipIndex, register              );
            var low  = ReadRuntimeRegister(access, chipIndex, (ushort)(register + 1));

            return high.HasValue && low.HasValue ? (ushort)((high.Value << 8) | low.Value) : null;
        }

        /// <summary>
        /// Adds voltage readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        protected static void AddVoltageReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<VoltageDescriptor> descriptors)
        {
            AddVoltageReadings(access, readings, chip, descriptors, 0.008);
        }

        /// <summary>
        /// Adds voltage readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <param name="voltageStep">The voltage step used by the operation.</param>
        protected static void AddVoltageReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<VoltageDescriptor> descriptors,
            double voltageStep)
        {
            // Read and scale every configured Nuvoton voltage input into a mainboard sensor reading.
            foreach (var descriptor in descriptors)
            {
                var raw = ReadRuntimeRegister(access, chip.Index, descriptor.Register);

                if (!raw.HasValue)
                {
                    continue;
                }

                double? value = null;

                if (raw != InvalidVoltageRawValue)
                {
                    var pinVoltage = raw * voltageStep;

                    value = (pinVoltage + ((pinVoltage - descriptor.Vf) * descriptor.Ri / descriptor.Rf)) * descriptor.Multiplier;
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Voltage, descriptor.SensorID, descriptor.Name, descriptor.Register, raw.Value, value, HardwareUnits.Volts));
            }
        }

        /// <summary>
        /// Adds fan readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        protected static void AddFanReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<FanDescriptor> descriptors)
        {
            // Read the complete register group under one hardware-access scope before converting raw sensor values.
            foreach (var descriptor in descriptors)
            {
                var raw = ReadRuntimeWord(access, chip.Index, descriptor.Register);

                if (!raw.HasValue)
                {
                    continue;
                }

                double? rpm = null;

                if (descriptor.DirectRpm)
                {
                    if (raw != 0 && raw != 0xFFFF)
                    {
                        rpm = raw;
                    }
                }
                else if (raw.Value != descriptor.StoppedRawValue)
                {
                    ushort counter;

                    if (descriptor.Packed13Bit)
                    {
                        counter = (ushort)(((raw.Value >> 8) << 5) | (raw.Value & 0x1F));
                    }
                    else
                    {
                        counter = (ushort)(raw & descriptor.CounterMask);
                    }

                    counter = (ushort)(counter & descriptor.CounterMask);

                    if (counter >= descriptor.MinimumCounter && counter != descriptor.InvalidCounter)
                    {
                        rpm = FanCounterClock / counter;
                    }
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Fan, descriptor.SensorID, descriptor.Name, descriptor.Register, raw.Value, rpm, HardwareUnits.RevolutionsPerMinute));
            }
        }

        /// <summary>
        /// Adds flow readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        protected static void AddFlowReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<FlowDescriptor> descriptors)
        {
            // Decode every configured flow counter with its model-specific pulses-per-litre factor.
            foreach (var descriptor in descriptors)
            {
                var high = ReadRuntimeRegister(access, chip.Index, descriptor.Register              );
                var low  = ReadRuntimeRegister(access, chip.Index, (ushort)(descriptor.Register + 1));

                if (!high.HasValue || !low.HasValue)
                {
                    continue;
                }

                var     raw     = (uint)((high << 8) | low);
                var     counter = (ushort)((high << WaterFlowHighShift) | (low >> WaterFlowLowShift));
                double? value   = null;

                if (counter != 0 && counter != InvalidWaterFlowCounterValue)
                {
                    value = counter / WaterFlowRawDivisor;
                }

                readings.Add(
                    CreateReading(
                        chip,
                        MainboardSensorType.Flow,
                        descriptor.SensorID,
                        descriptor.Name,
                        descriptor.Register,
                        raw,
                        value,
                        "l/m"));
            }
        }

        /// <summary>
        /// Adds signed byte temperature readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        protected static void AddSignedByteTemperatureReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<TemperatureDescriptor> descriptors)
        {
            // Read every signed-byte temperature channel while filtering unavailable register values.
            foreach (var descriptor in descriptors)
            {
                try
                {
                    var raw = ReadRuntimeRegister(access, chip.Index, descriptor.Register);

                    if (!raw.HasValue)
                    {
                        continue;
                    }

                    double? value = null;

                    if (IsValidSignedByteTemperature(raw.Value))
                    {
                        value = unchecked((sbyte)raw.Value) * descriptor.Multiplier + descriptor.Offset;
                    }

                    readings.Add(CreateReading(chip, MainboardSensorType.Temperature, descriptor.SensorID, descriptor.Name, descriptor.Register, raw.Value, value, HardwareUnits.Celsius));
                }
                catch
                {
                    // Keep the remaining temperature channels readable if one register is unsupported on a specific chip.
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
        protected static bool IsValidSignedByteTemperature(byte raw)
        {
            if (raw == InvalidOpenTemperatureRawValue
             || raw == InvalidLegacyTemperatureRawValue
             || (raw >= InvalidPositiveTemperatureRawValueStart && raw <= InvalidPositiveTemperatureRawValueEnd))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Creates reading.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="sensorID">The sensor ID used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="value">The value to use for create reading.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <returns>A new reading instance.</returns>
        protected static MainboardSensorReading CreateReading(
            MainboardChipDevice chip,
            MainboardSensorType sensorType,
            string sensorID,
            string name,
            ushort register,
            uint rawValue,
            double? value,
            string unit)
        {
            return new MainboardSensorReading
            {
                ChipIndex  = chip.Index,
                Vendor     = chip.Identity.Vendor,
                Chip       = chip.Identity.Chip,
                VendorName = chip.Identity.VendorName,
                ChipName   = chip.Identity.ChipName,
                SensorType = sensorType,
                SensorID   = sensorID,
                Name       = name,
                Register   = register,
                RawValue   = rawValue,
                Value      = value,
                Unit       = unit,
            };
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents voltage descriptor data.
        /// </summary>
        protected readonly struct VoltageDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="VoltageDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="multiplier">The multiplier used by the operation.</param>
            /// <param name="ri">The ri used by the operation.</param>
            /// <param name="rf">The rf used by the operation.</param>
            /// <param name="vf">The vf used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public VoltageDescriptor(string name, ushort register, double multiplier = 1.0, double ri = 0.0, double rf = 1.0, double vf = 0.0, string sensorID = "")
            {
                Name       = name;
                Register   = register;
                Multiplier = multiplier;
                Ri         = ri;
                Rf         = rf;
                Vf         = vf;
                SensorID   = string.IsNullOrWhiteSpace(sensorID) ? $"VOLTAGE:{register:X3}" : sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public ushort Register { get; }

            /// <summary>
            /// Gets the multiplier.
            /// </summary>
            public double Multiplier { get; }

            /// <summary>
            /// Gets the ri.
            /// </summary>
            public double Ri { get; }

            /// <summary>
            /// Gets the rf.
            /// </summary>
            public double Rf { get; }

            /// <summary>
            /// Gets the vf.
            /// </summary>
            public double Vf { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        /// <summary>
        /// Represents temperature descriptor data.
        /// </summary>
        protected readonly struct TemperatureDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TemperatureDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="multiplier">The multiplier used by the operation.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public TemperatureDescriptor(string name, ushort register, double multiplier = 1.0, double offset = 0.0, string sensorID = "")
            {
                Name       = name;
                Register   = register;
                Multiplier = multiplier;
                Offset     = offset;
                SensorID   = string.IsNullOrWhiteSpace(sensorID) ? $"TEMPERATURE:{register:X3}" : sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public ushort Register { get; }

            /// <summary>
            /// Gets the multiplier.
            /// </summary>
            public double Multiplier { get; }

            /// <summary>
            /// Gets the offset.
            /// </summary>
            public double Offset { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        /// <summary>
        /// Represents fan descriptor data.
        /// </summary>
        protected readonly struct FanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="directRpm">The direct RPM used by the operation.</param>
            /// <param name="packed13Bit">The packed 13 bit used by the operation.</param>
            /// <param name="counterMask">The counter mask used by the operation.</param>
            /// <param name="invalidCounter">The invalid counter used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="minimumCounter">The smallest valid tachometer count.</param>
            /// <param name="stoppedRawValue">The raw register pair for a stopped fan. Null when no special pattern applies.</param>
            public FanDescriptor(
                string name,
                ushort register,
                bool directRpm = false,
                bool packed13Bit = false,
                ushort counterMask = 0xFFFF,
                ushort invalidCounter = 0xFFFF,
                string sensorID = "",
                ushort minimumCounter = 1,
                ushort? stoppedRawValue = null)
            {
                Name            = name;
                Register        = register;
                DirectRpm       = directRpm;
                Packed13Bit     = packed13Bit;
                CounterMask     = counterMask;
                InvalidCounter  = invalidCounter;
                SensorID        = string.IsNullOrWhiteSpace(sensorID) ? $"FAN:{register:X3}" : sensorID;
                MinimumCounter  = minimumCounter;
                StoppedRawValue = stoppedRawValue;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public ushort Register { get; }

            /// <summary>
            /// Gets the direct RPM.
            /// </summary>
            public bool DirectRpm { get; }

            /// <summary>
            /// Gets the packed 13 bit.
            /// </summary>
            public bool Packed13Bit { get; }

            /// <summary>
            /// Gets the counter mask.
            /// </summary>
            public ushort CounterMask { get; }

            /// <summary>
            /// Gets the invalid counter.
            /// </summary>
            public ushort InvalidCounter { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            /// <summary>
            /// Gets the smallest valid tachometer count.
            /// </summary>
            public ushort MinimumCounter { get; }

            /// <summary>
            /// Gets the optional raw register pair that represents a stopped fan.
            /// </summary>
            public ushort? StoppedRawValue { get; }

            #endregion
        }

        /// <summary>
        /// Represents flow descriptor data.
        /// </summary>
        protected readonly struct FlowDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FlowDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public FlowDescriptor(string name, ushort register, string sensorID)
            {
                Name     = name;
                Register = register;
                SensorID = sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public ushort Register { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        #endregion
    }
}
