// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides VIA vt 1211 sensor services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class ViaVt1211SensorProvider : NuvotonSensorProviderBase
    {
        #region Fields

        /// <summary>
        /// Defines the fixed voltage raw multiplier value used by this component.
        /// </summary>
        private const double VoltageRawMultiplier     = 25.0;

        /// <summary>
        /// Defines the byte offset used to locate voltage raw offset in the native payload.
        /// </summary>
        private const double VoltageRawOffset         = 133.0;

        /// <summary>
        /// Defines the fixed voltage raw divisor value used by this component.
        /// </summary>
        private const double VoltageRawDivisor        = 2628.0;

        /// <summary>
        /// Defines the fixed temperature raw divisor value used by this component.
        /// </summary>
        private const double TemperatureRawDivisor    = 0.9528;

        /// <summary>
        /// Defines the byte offset used to locate default temperature offset in the native payload.
        /// </summary>
        private const double DefaultTemperatureOffset = 80.0;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const double ViaFanCounterClock       = 0x140000;

        /// <summary>
        /// Stores the known voltage descriptors entries used by this component.
        /// </summary>
        private static readonly ViaVoltageDescriptor[] s_voltageDescriptors =
        {
            new("CPUcore0", 0x23, 1.025, "VT1211.CPUCORE0"),
            new("+3.3 V"  , 0x22, 1.700, "VT1211.3V"      ),
            new("+5V"     , 0x25, 2.500, "VT1211.5V"      ),
            new("+12V"    , 0x26, 6.150, "VT1211.12V"     ),
        };

        /// <summary>
        /// Stores the known temperature descriptors entries used by this component.
        /// </summary>
        private static readonly ViaTemperatureDescriptor[] s_temperatureDescriptors =
        {
            new("CPU"        , 0x1F, "VT1211.TEMP0"),
            new("Motherboard", 0x21, "VT1211.TEMP1"),
            new("Auxiliary"  , 0x20, "VT1211.TEMP2"),
        };

        /// <summary>
        /// Stores the known fan descriptors entries used by this component.
        /// </summary>
        private static readonly ViaFanDescriptor[] s_fanDescriptors =
        {
            new("CPU Fan"    , 0x29, 0x47, 4, "VT1211.FAN0"),
            new("Chassis Fan", 0x2A, 0x47, 6, "VT1211.FAN1"),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Chip == MainboardChipModel.ViaVT1211;
        }

        /// <inheritdoc/>
        public override IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            AddVoltageReadings(access, readings, chip);

            AddTemperatureReadings(access, readings, chip);

            AddFanReadings(access, readings, chip);

            return readings;
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds voltage readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        private static void AddVoltageReadings(IMainboardChipAccess access, List<MainboardSensorReading> readings, MainboardChipDevice chip)
        {
            // Read and scale every VT1211 voltage channel from its descriptor.
            foreach (var descriptor in s_voltageDescriptors)
            {
                var raw = ReadRuntimeRegister(access, chip.Index, descriptor.Register);

                if (!raw.HasValue)
                {
                    continue;
                }

                double? value = null;

                if (raw != 0 && raw != 0xFF)
                {
                    value = ((raw * VoltageRawMultiplier + VoltageRawOffset) / VoltageRawDivisor) * descriptor.Multiplier;
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Voltage, descriptor.SensorID, descriptor.Name, descriptor.Register, raw.Value, value, HardwareUnits.Volts));
            }
        }

        /// <summary>
        /// Adds temperature readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        private static void AddTemperatureReadings(IMainboardChipAccess access, List<MainboardSensorReading> readings, MainboardChipDevice chip)
        {
            // Read and decode every VT1211 temperature channel from its descriptor.
            foreach (var descriptor in s_temperatureDescriptors)
            {
                var raw = ReadRuntimeRegister(access, chip.Index, descriptor.Register);

                if (!raw.HasValue)
                {
                    continue;
                }

                double? value = null;

                if (raw != 0 && raw != 0x80 && raw != 0xFF)
                {
                    value = (raw / TemperatureRawDivisor) - DefaultTemperatureOffset;
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Temperature, descriptor.SensorID, descriptor.Name, descriptor.Register, raw.Value, value, HardwareUnits.Celsius));
            }
        }

        /// <summary>
        /// Adds fan readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        private static void AddFanReadings(IMainboardChipAccess access, List<MainboardSensorReading> readings, MainboardChipDevice chip)
        {
            // Read every VT1211 fan counter and convert valid divisors into speed readings.
            foreach (var descriptor in s_fanDescriptors)
            {
                var counter         = ReadRuntimeRegister(access, chip.Index, descriptor.CounterRegister);
                var divisorRegister = ReadRuntimeRegister(access, chip.Index, descriptor.DivisorRegister);

                if (!counter.HasValue || !divisorRegister.HasValue)
                {
                    continue;
                }

                var     divisorBits = (divisorRegister >> descriptor.DivisorShift) & 0x03;
                var     divisor     = 1 << divisorBits;
                var     raw         = (uint)((divisorRegister << 8) | counter);
                double? rpm         = null;

                if (counter != 0 && counter != 0xFF && divisor != 0)
                {
                    rpm = ViaFanCounterClock / (counter * divisor);
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Fan, descriptor.SensorID, descriptor.Name, descriptor.CounterRegister, raw, rpm, HardwareUnits.RevolutionsPerMinute));
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents VIA voltage descriptor data.
        /// </summary>
        readonly struct ViaVoltageDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ViaVoltageDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="multiplier">The multiplier used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public ViaVoltageDescriptor(string name, ushort register, double multiplier, string sensorID)
            {
                Name       = name;
                Register   = register;
                Multiplier = multiplier;
                SensorID   = sensorID;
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
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        /// <summary>
        /// Represents VIA temperature descriptor data.
        /// </summary>
        readonly struct ViaTemperatureDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ViaTemperatureDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public ViaTemperatureDescriptor(string name, ushort register, string sensorID)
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

        /// <summary>
        /// Represents VIA fan descriptor data.
        /// </summary>
        readonly struct ViaFanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ViaFanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="counterRegister">The counter register used by the operation.</param>
            /// <param name="divisorRegister">The divisor register used by the operation.</param>
            /// <param name="divisorShift">The divisor shift used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public ViaFanDescriptor(string name, ushort counterRegister, ushort divisorRegister, int divisorShift, string sensorID)
            {
                Name            = name;
                CounterRegister = counterRegister;
                DivisorRegister = divisorRegister;
                DivisorShift    = divisorShift;
                SensorID        = sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the counter register.
            /// </summary>
            public ushort CounterRegister { get; }

            /// <summary>
            /// Gets the divisor register.
            /// </summary>
            public ushort DivisorRegister { get; }

            /// <summary>
            /// Gets the divisor shift.
            /// </summary>
            public int DivisorShift { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        #endregion
    }
}
