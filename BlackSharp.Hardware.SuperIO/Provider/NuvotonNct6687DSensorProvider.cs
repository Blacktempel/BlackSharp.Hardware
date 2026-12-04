// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides Nuvoton NCT6687D sensor services to the hardware monitoring pipeline.
    /// </summary>
    public class NuvotonNct6687DSensorProvider : NuvotonSensorProviderBase
    {
        #region Constructor

        /// <summary>
        /// Initializes the provider with the standard tachometer channels.
        /// </summary>
        public NuvotonNct6687DSensorProvider()
            : this(MainboardIdentity.Empty)
        {
        }

        /// <summary>
        /// Selects the tachometer channels for the reported mainboard.
        /// </summary>
        /// <param name="mainboard">The reported mainboard identity.</param>
        internal NuvotonNct6687DSensorProvider(MainboardIdentity mainboard)
        {
            _nct6687DFanDescriptors = MsiMegZ790Godlike.MatchesProduct(mainboard)
                ? s_godlikeFanDescriptors
                : s_fanDescriptors;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the hardware register used for temperature base register.
        /// </summary>
        private const ushort TemperatureBaseRegister                = 0x100;

        /// <summary>
        /// Identifies the hardware register used for extended voltage base register.
        /// </summary>
        private const ushort ExtendedVoltageBaseRegister            = 0x840;

        /// <summary>
        /// Identifies the hardware register used for fan base register.
        /// </summary>
        private const ushort FanBaseRegister                        = 0x140;

        /// <summary>
        /// Identifies the hardware register used for hardware monitor configuration register.
        /// </summary>
        private const ushort HardwareMonitorConfigurationRegister   = 0x180;

        /// <summary>
        /// Identifies the hardware register used for customer ID register.
        /// </summary>
        private const ushort CustomerIDRegister                     = 0x602;

        /// <summary>
        /// Identifies the hardware register used for voltage sensor configuration base register.
        /// </summary>
        private const ushort VoltageSensorConfigurationBaseRegister = 0x1BB;

        /// <summary>
        /// Defines the bit mask used to extract hardware monitor enable mask.
        /// </summary>
        private const byte   HardwareMonitorEnableMask              = 0x80;

        /// <summary>
        /// Defines the fixed invalid temperature value value used by this component.
        /// </summary>
        private const byte   InvalidTemperatureValue                = 0x80;

        /// <summary>
        /// Defines the fixed invalid extended voltage high value value used by this component.
        /// </summary>
        private const byte   InvalidExtendedVoltageHighValue        = 0xFF;

        /// <summary>
        /// Defines the fixed invalid temperature raw value value used by this component.
        /// </summary>
        private const ushort InvalidTemperatureRawValue             = 0xFFFF;

        /// <summary>
        /// Defines the fixed invalid voltage raw value value used by this component.
        /// </summary>
        private const ushort InvalidVoltageRawValue                 = 0xFFFF;

        /// <summary>
        /// Defines the fixed minimum temperature value used by this component.
        /// </summary>
        private const double MinimumTemperature                     = -55.0;

        /// <summary>
        /// Defines the fixed maximum temperature value used by this component.
        /// </summary>
        private const double MaximumTemperature                     = 125.0;

        /// <summary>
        /// Defines the fixed temperature fraction bit value used by this component.
        /// </summary>
        private const int    TemperatureFractionBit                 = 7;

        /// <summary>
        /// Defines the fixed temperature fraction step value used by this component.
        /// </summary>
        private const double TemperatureFractionStep                = 0.5;

        /// <summary>
        /// Defines the fixed voltage sensor configuration start value value used by this component.
        /// </summary>
        private const byte   VoltageSensorConfigurationStartValue   = 0x61;

        /// <summary>
        /// Defines the expected size of voltage sensor configuration count.
        /// </summary>
        private const int    VoltageSensorConfigurationCount        = 5;

        /// <summary>
        /// Defines the expected size of extended voltage count.
        /// </summary>
        private const int    ExtendedVoltageCount                   = 6;

        /// <summary>
        /// Defines the fixed register pair stride value used by this component.
        /// </summary>
        private const int    RegisterPairStride                     = 2;

        /// <summary>
        /// Identifies the high byte of the SYS_FAN7 tachometer counter.
        /// </summary>
        private const ushort SystemFan7CounterRegister              = 0x852;

        /// <summary>
        /// Identifies the raw SYS_FAN7 value reported when the tachometer has no signal.
        /// </summary>
        private const ushort SystemFan7StoppedRawValue              = 0xFFF8;

        /// <summary>
        /// Specifies the smallest valid SYS_FAN7 counter value.
        /// </summary>
        private const ushort SystemFan7MinimumCounter               = 0x15;

        /// <summary>
        /// Identifies the saturated SYS_FAN7 counter value.
        /// </summary>
        private const ushort SystemFan7SaturatedCounter             = 0x1FFF;

        /// <summary>
        /// Defines the bit shift applied when decoding extended voltage fraction shift.
        /// </summary>
        private const int    ExtendedVoltageFractionShift           = 6;

        /// <summary>
        /// Defines the bit mask used to extract extended voltage fraction mask.
        /// </summary>
        private const byte   ExtendedVoltageFractionMask            = 0x03;

        /// <summary>
        /// Defines the fixed extended voltage high value multiplier value used by this component.
        /// </summary>
        private const int    ExtendedVoltageHighValueMultiplier     = 4;

        /// <summary>
        /// Defines the fixed extended voltage step value used by this component.
        /// </summary>
        private const double ExtendedVoltageStep                    = 0.002;

        /// <summary>
        /// Stores the known temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_temperatureDescriptors = CreateTemperatureDescriptors(11);

        /// <summary>
        /// Stores the known NCT6687DR temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_nct6687DRTemperatureDescriptors = CreateTemperatureDescriptors(7);

        /// <summary>
        /// Stores the known voltage descriptors entries used by this component.
        /// </summary>
        private static readonly VoltageDescriptor[] s_voltageDescriptors = CreateVoltageDescriptors();

        /// <summary>
        /// Stores the known extended voltage descriptors entries used by this component.
        /// </summary>
        private static readonly ExtendedVoltageDescriptor[] s_extendedVoltageDescriptors = CreateExtendedVoltageDescriptors();

        /// <summary>
        /// Stores the known flow descriptors entries used by this component.
        /// </summary>
        private static readonly FlowDescriptor[] s_flowDescriptors =
        {
            new("Water Flow", WaterFlowCounterRegister, "NCT6687D.FLOW1"),
        };

        /// <summary>
        /// Stores the known fan descriptors entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_fanDescriptors =
        {
            new("Fan #1" , FanBaseRegister + 0x00, true, sensorID: "NCT6687D.FAN1" ),
            new("Fan #2" , FanBaseRegister + 0x02, true, sensorID: "NCT6687D.FAN2" ),
            new("Fan #3" , FanBaseRegister + 0x04, true, sensorID: "NCT6687D.FAN3" ),
            new("Fan #4" , FanBaseRegister + 0x06, true, sensorID: "NCT6687D.FAN4" ),
            new("Fan #5" , FanBaseRegister + 0x08, true, sensorID: "NCT6687D.FAN5" ),
            new("Fan #6" , FanBaseRegister + 0x0A, true, sensorID: "NCT6687D.FAN6" ),
            new("Fan #7" , FanBaseRegister + 0x0C, true, sensorID: "NCT6687D.FAN7" ),
            new("Fan #8" , FanBaseRegister + 0x0E, true, sensorID: "NCT6687D.FAN8" ),
            new("Fan #9" , FanBaseRegister + 0x10, true, sensorID: "NCT6687D.FAN9" ),
            new("Fan #10", FanBaseRegister + 0x12, true, sensorID: "NCT6687D.FAN10"),
            new("Fan #11", FanBaseRegister + 0x14, true, sensorID: "NCT6687D.FAN11"),
            new("Fan #12", FanBaseRegister + 0x16, true, sensorID: "NCT6687D.FAN12"),
            new("Fan #13", FanBaseRegister + 0x18, true, sensorID: "NCT6687D.FAN13"),
            new("Fan #14", FanBaseRegister + 0x1A, true, sensorID: "NCT6687D.FAN14"),
            new("Fan #15", FanBaseRegister + 0x1C, true, sensorID: "NCT6687D.FAN15"),
            new("Fan #16", FanBaseRegister + 0x1E, true, sensorID: "NCT6687D.FAN16"),
        };

        /// <summary>
        /// Stores the known NCT6687DR fan descriptors entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_nct6687DRFanDescriptors =
        {
            new("Fan #1" , FanBaseRegister + 0x00, true, sensorID: "NCT6687D.FAN1" ),
            new("Fan #2" , FanBaseRegister + 0x02, true, sensorID: "NCT6687D.FAN2" ),
            new("Fan #3" , FanBaseRegister + 0x04, true, sensorID: "NCT6687D.FAN3" ),
            new("Fan #4" , FanBaseRegister + 0x06, true, sensorID: "NCT6687D.FAN4" ),
            new("Fan #5" , FanBaseRegister + 0x08, true, sensorID: "NCT6687D.FAN5" ),
            new("Fan #6" , FanBaseRegister + 0x0A, true, sensorID: "NCT6687D.FAN6" ),
            new("Fan #7" , FanBaseRegister + 0x0C, true, sensorID: "NCT6687D.FAN7" ),
            new("Fan #8" , FanBaseRegister + 0x0E, true, sensorID: "NCT6687D.FAN8" ),
            new("Fan #9" , FanBaseRegister + 0x10, true, sensorID: "NCT6687D.FAN9" ),
            new("Fan #10", FanBaseRegister + 0x12, true, sensorID: "NCT6687D.FAN10"),
            new("Fan #11", FanBaseRegister + 0x1E, true, sensorID: "NCT6687D.FAN11"),
            new("Fan #12", FanBaseRegister + 0x1C, true, sensorID: "NCT6687D.FAN12"),
            new("Fan #13", FanBaseRegister + 0x1A, true, sensorID: "NCT6687D.FAN13"),
            new("Fan #14", FanBaseRegister + 0x18, true, sensorID: "NCT6687D.FAN14"),
            new("Fan #15", FanBaseRegister + 0x16, true, sensorID: "NCT6687D.FAN15"),
            new("Fan #16", FanBaseRegister + 0x14, true, sensorID: "NCT6687D.FAN16"),
        };

        /// <summary>
        /// Stores the standard tachometer channels plus the GODLIKE system fan counter.
        /// </summary>
        private static readonly FanDescriptor[] s_godlikeFanDescriptors = s_fanDescriptors
            .Append(new FanDescriptor(
                "Fan #17",
                SystemFan7CounterRegister,
                packed13Bit: true,
                counterMask: SystemFan7SaturatedCounter,
                invalidCounter: SystemFan7SaturatedCounter,
                sensorID: MsiMegZ790Godlike.SystemFan7SensorID,
                minimumCounter: SystemFan7MinimumCounter,
                stoppedRawValue: SystemFan7StoppedRawValue))
            .ToArray();

        /// <summary>
        /// Stores the tachometer descriptors for the selected NCT6687D layout.
        /// </summary>
        private readonly IReadOnlyList<FanDescriptor> _nct6687DFanDescriptors;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardChipDevice chip)
        {
            switch (chip.Identity.Chip)
            {
                case MainboardChipModel.NuvotonNCT6681D:
                case MainboardChipModel.NuvotonNCT6683DT:
                case MainboardChipModel.NuvotonNCT6685D:
                case MainboardChipModel.NuvotonNCT6686D:
                case MainboardChipModel.NuvotonNCT6686A:
                case MainboardChipModel.NuvotonNCT6687D:
                case MainboardChipModel.NuvotonNCT6687DR:
                case MainboardChipModel.NuvotonNCT5887D:
                    return true;

                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        public override IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            Initialize(access, chip.Index);

            AddNct6687DTemperatureReadings(access, readings, chip, GetTemperatureDescriptors(chip.Identity.Chip));

            AddNct6687DVoltageReadings(access, readings, chip, s_voltageDescriptors);
            AddNct6687DExtendedVoltageReadings(access, readings, chip, s_extendedVoltageDescriptors);

            AddFlowReadings(access, readings, chip, s_flowDescriptors);

            AddFanReadings(access, readings, chip, GetFanDescriptors(chip.Identity.Chip));

            return readings;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates temperature descriptors.
        /// </summary>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The newly created temperature descriptors entries.</returns>
        private static TemperatureDescriptor[] CreateTemperatureDescriptors(int count)
        {
            var descriptors = new TemperatureDescriptor[count];

            for (int i = 0; i < descriptors.Length; ++i)
            {
                descriptors[i] = new TemperatureDescriptor($"Temperature #{i + 1}", (ushort)(TemperatureBaseRegister + (i * 2)), sensorID: $"NCT6687D.TEMP{i + 1}");
            }

            return descriptors;
        }

        /// <summary>
        /// Creates voltage descriptors.
        /// </summary>
        /// <returns>The newly created voltage descriptors entries.</returns>
        private static VoltageDescriptor[] CreateVoltageDescriptors()
        {
            return new[]
            {
                new VoltageDescriptor("VIN0" , 0x120, sensorID: "NCT6687D.VIN0" ),
                new VoltageDescriptor("VIN1" , 0x122, sensorID: "NCT6687D.VIN1" ),
                new VoltageDescriptor("VIN2" , 0x124, sensorID: "NCT6687D.VIN2" ),
                new VoltageDescriptor("VIN3" , 0x126, sensorID: "NCT6687D.VIN3" ),
                new VoltageDescriptor("VIN4" , 0x128, sensorID: "NCT6687D.VIN4" ),
                new VoltageDescriptor("VIN5" , 0x12A, sensorID: "NCT6687D.VIN5" ),
                new VoltageDescriptor("VIN6" , 0x12C, sensorID: "NCT6687D.VIN6" ),
                new VoltageDescriptor("VIN7" , 0x12E, sensorID: "NCT6687D.VIN7" ),
                new VoltageDescriptor("VIN8" , 0x130, sensorID: "NCT6687D.VIN8" ),
                new VoltageDescriptor("VIN9" , 0x13A, sensorID: "NCT6687D.VIN9" ),
                new VoltageDescriptor("VIN10", 0x13E, sensorID: "NCT6687D.VIN10"),
                new VoltageDescriptor("VIN11", 0x136, sensorID: "NCT6687D.VIN11"),
                new VoltageDescriptor("VIN12", 0x138, sensorID: "NCT6687D.VIN12"),
                new VoltageDescriptor("VIN13", 0x13C, sensorID: "NCT6687D.VIN13"),
            };
        }

        /// <summary>
        /// Creates extended voltage descriptors.
        /// </summary>
        /// <returns>The newly created extended voltage descriptors entries.</returns>
        private static ExtendedVoltageDescriptor[] CreateExtendedVoltageDescriptors()
        {
            var descriptors = new ExtendedVoltageDescriptor[ExtendedVoltageCount];

            for (int i = 0; i < descriptors.Length; ++i)
            {
                descriptors[i] = new ExtendedVoltageDescriptor($"V{i}", (ushort)(ExtendedVoltageBaseRegister + (i * RegisterPairStride)), $"NCT6687D.V{i}");
            }

            return descriptors;
        }

        /// <summary>
        /// Retrieves temperature descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested temperature descriptors entries.</returns>
        private static IReadOnlyList<TemperatureDescriptor> GetTemperatureDescriptors(MainboardChipModel chip)
        {
            return chip == MainboardChipModel.NuvotonNCT6687DR ? s_nct6687DRTemperatureDescriptors : s_temperatureDescriptors;
        }

        /// <summary>
        /// Retrieves fan descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan descriptors entries.</returns>
        private IReadOnlyList<FanDescriptor> GetFanDescriptors(MainboardChipModel chip)
        {
            if (chip == MainboardChipModel.NuvotonNCT6687D)
            {
                return _nct6687DFanDescriptors;
            }

            return chip == MainboardChipModel.NuvotonNCT6687DR ? s_nct6687DRFanDescriptors : s_fanDescriptors;
        }

        /// <summary>
        /// Processes initialize for the Nuvoton NCT6687D sensor component.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        private static void Initialize(IMainboardChipAccess access, uint chipIndex)
        {
            var monitorConfiguration = ReadRuntimeRegister(access, chipIndex, HardwareMonitorConfigurationRegister);

            if ((monitorConfiguration & HardwareMonitorEnableMask) == 0)
            {
                WriteRuntimeRegister(access, chipIndex, HardwareMonitorConfigurationRegister, (byte)(monitorConfiguration | HardwareMonitorEnableMask));
            }

            // Configure every voltage sensor slot with the required source-selection register value.
            for (int i = 0; i < VoltageSensorConfigurationCount; ++i)
            {
                WriteRuntimeRegister(
                    access,
                    chipIndex,
                    (ushort)(VoltageSensorConfigurationBaseRegister + i),
                    (byte)(VoltageSensorConfigurationStartValue + i));
            }
        }

        /// <summary>
        /// Adds NCT6687D temperature readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddNct6687DTemperatureReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<TemperatureDescriptor> descriptors)
        {
            // Decode every NCT6687D temperature descriptor from the current sensor bank.
            foreach (var descriptor in descriptors)
            {
                var     high  = ReadRuntimeRegister(access, chip.Index, descriptor.Register              );
                var     low   = ReadRuntimeRegister(access, chip.Index, (ushort)(descriptor.Register + 1));

                // Temperature is a signed high byte plus a single half-degree fraction bit in the low byte.
                var     raw   = (uint)((high << 8) | low);
                double? value = null;

                // Reject controller sentinels before sign extension and plausibility validation.
                if (raw != 0 && high != InvalidTemperatureValue && raw != InvalidTemperatureRawValue)
                {
                    var temperature = unchecked((sbyte)high) + (((low >> TemperatureFractionBit) & 0x01) * TemperatureFractionStep);

                    if (temperature >= MinimumTemperature && temperature <= MaximumTemperature)
                    {
                        value = temperature;
                    }
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Temperature, descriptor.SensorID, descriptor.Name, descriptor.Register, raw, value, HardwareUnits.Celsius));
            }
        }

        /// <summary>
        /// Adds NCT6687D voltage readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddNct6687DVoltageReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<VoltageDescriptor> descriptors)
        {
            // Decode and scale every standard NCT6687D voltage descriptor.
            foreach (var descriptor in descriptors)
            {
                var     high  = ReadRuntimeRegister(access, chip.Index, descriptor.Register              );
                var     low   = ReadRuntimeRegister(access, chip.Index, (ushort)(descriptor.Register + 1));
                var     raw   = (uint)((high << 8) | low);
                double? value = !high.HasValue || !low.HasValue || raw == 0 || raw == InvalidVoltageRawValue ? null : ConvertVoltage(high.Value, low.Value);

                readings.Add(CreateReading(chip, MainboardSensorType.Voltage, descriptor.SensorID, descriptor.Name, descriptor.Register, raw, value, HardwareUnits.Volts));
            }
        }

        /// <summary>
        /// Adds NCT6687D extended voltage readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddNct6687DExtendedVoltageReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<ExtendedVoltageDescriptor> descriptors)
        {
            // Decode every extended NCT6687D voltage descriptor that is valid for this chip revision.
            foreach (var descriptor in descriptors)
            {
                var     high  = ReadRuntimeRegister(access, chip.Index, descriptor.Register              );
                var     low   = ReadRuntimeRegister(access, chip.Index, (ushort)(descriptor.Register + 1));
                var     raw   = (uint)((high << 8) | low);
                double? value = null;

                if (high != 0 && high != InvalidExtendedVoltageHighValue)
                {
                    value = (((low >> ExtendedVoltageFractionShift) & ExtendedVoltageFractionMask)
                        + (ExtendedVoltageHighValueMultiplier * high)) * ExtendedVoltageStep;
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Voltage, descriptor.SensorID, descriptor.Name, descriptor.Register, raw, value, HardwareUnits.Volts));
            }
        }

        /// <summary>
        /// Converts voltage.
        /// </summary>
        /// <param name="high">The high used by the operation.</param>
        /// <param name="low">The low used by the operation.</param>
        /// <returns>The converted voltage value.</returns>
        private static double ConvertVoltage(byte high, byte low)
        {
            return 0.001 * ((high << 4) | (low >> 4));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents extended voltage descriptor data.
        /// </summary>
        readonly struct ExtendedVoltageDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ExtendedVoltageDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public ExtendedVoltageDescriptor(string name, ushort register, string sensorID)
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
