// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides Nuvoton NCT6795D sensor services to the hardware monitoring pipeline.
    /// </summary>
    public class NuvotonNct6795DSensorProvider : NuvotonSensorProviderBase
    {
        #region Fields

        /// <summary>
        /// Stores the known voltage descriptors entries used by this component.
        /// </summary>
        private static readonly VoltageDescriptor[] s_voltageDescriptors =
        {
            new("Vcore", 0x480, sensorID: "NCT6795D.VIN0" ),
            new("VIN1" , 0x481, sensorID: "NCT6795D.VIN1" ),
            new("AVSB" , 0x482, 2.0, sensorID: "NCT6795D.VIN2" ),
            new("3VCC" , 0x483, 2.0, sensorID: "NCT6795D.VIN3" ),
            new("VIN0" , 0x484, sensorID: "NCT6795D.VIN4" ),
            new("VIN8" , 0x485, sensorID: "NCT6795D.VIN5" ),
            new("VIN4" , 0x486, sensorID: "NCT6795D.VIN6" ),
            new("3VSB" , 0x487, 2.0, sensorID: "NCT6795D.VIN7" ),
            new("VBAT" , 0x488, 2.0, sensorID: "NCT6795D.VIN8" ),
            new("VTT"  , 0x489, sensorID: "NCT6795D.VIN9" ),
            new("VIN5" , 0x48A, sensorID: "NCT6795D.VIN10"),
            new("VIN6" , 0x48B, sensorID: "NCT6795D.VIN11"),
            new("VIN2" , 0x48C, sensorID: "NCT6795D.VIN12"),
            new("VIN3" , 0x48D, sensorID: "NCT6795D.VIN13"),
            new("VIN7" , 0x48E, sensorID: "NCT6795D.VIN14"),
            new("VIN9" , 0x48F, sensorID: "NCT6795D.VIN15"),
            new("VHIF" , 0x498, 2.0, sensorID: "NCT6795D.VIN16"),
            new("VIN10", 0x4E7, sensorID: "NCT6795D.VIN17"),
            new("VIN11", 0x4F8, sensorID: "NCT6795D.VIN18"),
            new("VIN12", 0x4F9, sensorID: "NCT6795D.VIN19"),
            new("VIN13", 0x4FA, sensorID: "NCT6795D.VIN20"),
            new("VIN14", 0x4FB, sensorID: "NCT6795D.VIN21"),
        };

        /// <summary>
        /// Stores the known extended voltage descriptors entries used by this component.
        /// </summary>
        private static readonly ExtendedVoltageDescriptor[] s_extendedVoltageDescriptors =
        {
            new("V0", 0x840, "NCT6795D.V0"),
            new("V1", 0x842, "NCT6795D.V1"),
            new("V2", 0x844, "NCT6795D.V2"),
        };

        /// <summary>
        /// Stores the known base temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_baseTemperatureDescriptors =
        {
            new("Motherboard", 0x490, sensorID: "NCT6795D.TEMP0"),
            new("CPU"        , 0x491, sensorID: "NCT6795D.TEMP1"),
            new("AUXTIN0"    , 0x492, sensorID: "NCT6795D.TEMP2"),
            new("AUXTIN1"    , 0x493, sensorID: "NCT6795D.TEMP3"),
            new("AUXTIN2"    , 0x494, sensorID: "NCT6795D.TEMP4"),
            new("AUXTIN3"    , 0x495, sensorID: "NCT6795D.TEMP5"),
        };

        /// <summary>
        /// Stores the known extended NCT67 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_extendedNct679xTemperatureDescriptors =
        {
            new("Motherboard", 0x490, sensorID: "NCT6795D.TEMP0"),
            new("CPU"        , 0x491, sensorID: "NCT6795D.TEMP1"),
            new("AUXTIN0"    , 0x492, sensorID: "NCT6795D.TEMP2"),
            new("AUXTIN1"    , 0x493, sensorID: "NCT6795D.TEMP3"),
            new("AUXTIN2"    , 0x494, sensorID: "NCT6795D.TEMP4"),
            new("AUXTIN3"    , 0x495, sensorID: "NCT6795D.TEMP5"),
            new("AUXTIN4"    , 0x496, sensorID: "NCT6795D.TEMP6"),
            new("CPU PECI"   , 0x720, sensorID: "NCT6795D.TEMP7"),
        };

        /// <summary>
        /// Stores the known tsi NCT67 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_tsiNct679xTemperatureDescriptors =
        {
            new("Motherboard", 0x490, sensorID: "NCT6795D.TEMP0" ),
            new("CPU"        , 0x491, sensorID: "NCT6795D.TEMP1" ),
            new("AUXTIN0"    , 0x492, sensorID: "NCT6795D.TEMP2" ),
            new("AUXTIN1"    , 0x493, sensorID: "NCT6795D.TEMP3" ),
            new("AUXTIN2"    , 0x494, sensorID: "NCT6795D.TEMP4" ),
            new("AUXTIN3"    , 0x495, sensorID: "NCT6795D.TEMP5" ),
            new("AUXTIN4"    , 0x496, sensorID: "NCT6795D.TEMP6" ),
            new("CPU PECI"   , 0x720, sensorID: "NCT6795D.TEMP7" ),
            new("PCH TSI0"   , 0x409, sensorID: "NCT6795D.TEMP11"),
            new("PCH"        , 0x401, sensorID: "NCT6795D.TEMP12"),
            new("PCH TSI1"   , 0x40B, sensorID: "NCT6795D.TEMP13"),
            new("AUXTIN5"    , 0x5A2, sensorID: "NCT6795D.TEMP14"),
        };

        /// <summary>
        /// Stores the known NCT6797 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_nct6797TemperatureDescriptors =
        {
            new("Motherboard", 0x490, sensorID: "NCT6795D.TEMP0" ),
            new("CPU"        , 0x491, sensorID: "NCT6795D.TEMP1" ),
            new("AUXTIN0"    , 0x492, sensorID: "NCT6795D.TEMP2" ),
            new("AUXTIN1"    , 0x493, sensorID: "NCT6795D.TEMP3" ),
            new("AUXTIN2"    , 0x494, sensorID: "NCT6795D.TEMP4" ),
            new("AUXTIN3"    , 0x495, sensorID: "NCT6795D.TEMP5" ),
            new("AUXTIN4"    , 0x496, sensorID: "NCT6795D.TEMP6" ),
            new("CPU PECI"   , 0x720, sensorID: "NCT6795D.TEMP7" ),
            new("PCH TSI0"   , 0x409, sensorID: "NCT6795D.TEMP11"),
        };

        /// <summary>
        /// Stores the known NCT5584 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_nct5584TemperatureDescriptors =
        {
            new("Motherboard", 0x490, sensorID: "NCT6795D.TEMP0" ),
            new("CPU"        , 0x491, sensorID: "NCT6795D.TEMP1" ),
            new("AUXTIN0"    , 0x492, sensorID: "NCT6795D.TEMP2" ),
            new("AUXTIN1"    , 0x493, sensorID: "NCT6795D.TEMP3" ),
            new("AUXTIN2"    , 0x494, sensorID: "NCT6795D.TEMP4" ),
            new("AUXTIN3"    , 0x495, sensorID: "NCT6795D.TEMP5" ),
            new("PCH TSI0"   , 0x409, sensorID: "NCT6795D.TEMP11"),
            new("PCH"        , 0x401, sensorID: "NCT6795D.TEMP12"),
            new("PCH TSI1"   , 0x40B, sensorID: "NCT6795D.TEMP13"),
        };

        /// <summary>
        /// Stores the known NCT6701 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_nct6701TemperatureDescriptors =
        {
            new("Motherboard", 0x490, sensorID: "NCT6795D.TEMP0" ),
            new("CPU"        , 0x491, sensorID: "NCT6795D.TEMP1" ),
            new("AUXTIN0"    , 0x492, sensorID: "NCT6795D.TEMP2" ),
            new("AUXTIN1"    , 0x493, sensorID: "NCT6795D.TEMP3" ),
            new("AUXTIN2"    , 0x494, sensorID: "NCT6795D.TEMP4" ),
            new("AUXTIN3"    , 0x495, sensorID: "NCT6795D.TEMP5" ),
            new("CPU PECI"   , 0x720, sensorID: "NCT6795D.TEMP7" ),
            new("PCH TSI0"   , 0x409, sensorID: "NCT6795D.TEMP11"),
            new("AUXTIN5"    , 0x5A2, sensorID: "NCT6795D.TEMP14"),
            new("AUXTIN6"    , 0x5B0, sensorID: "NCT6795D.TEMP15"),
            new("AUXTIN7"    , 0x5B2, sensorID: "NCT6795D.TEMP16"),
            new("AUXTIN8"    , 0x5B4, sensorID: "NCT6795D.TEMP17"),
            new("AUXTIN9"    , 0x5B6, sensorID: "NCT6795D.TEMP18"),
        };

        /// <summary>
        /// Stores the known fan descriptors entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_fanDescriptors =
        {
            new("Fan #1", 0x4B0, packed13Bit: true, counterMask: 0x1FFF, invalidCounter: 0x1FFF, sensorID: "NCT6795D.FAN1"),
            new("Fan #2", 0x4B2, packed13Bit: true, counterMask: 0x1FFF, invalidCounter: 0x1FFF, sensorID: "NCT6795D.FAN2"),
            new("Fan #3", 0x4B4, packed13Bit: true, counterMask: 0x1FFF, invalidCounter: 0x1FFF, sensorID: "NCT6795D.FAN3"),
            new("Fan #4", 0x4B6, packed13Bit: true, counterMask: 0x1FFF, invalidCounter: 0x1FFF, sensorID: "NCT6795D.FAN4"),
            new("Fan #5", 0x4B8, packed13Bit: true, counterMask: 0x1FFF, invalidCounter: 0x1FFF, sensorID: "NCT6795D.FAN5"),
            new("Fan #6", 0x4BA, packed13Bit: true, counterMask: 0x1FFF, invalidCounter: 0x1FFF, sensorID: "NCT6795D.FAN6"),
            new("Fan #7", 0x4CC, packed13Bit: true, counterMask: 0x1FFF, invalidCounter: 0x1FFF, sensorID: "NCT6795D.FAN7"),
        };

        /// <summary>
        /// Stores the known extended fan descriptors entries used by this component.
        /// </summary>
        private static readonly ExtendedFanDescriptor[] s_extendedFanDescriptors =
        {
            new("Fan #8", 0x850, "NCT6795D.FAN8"),
            new("Fan #9", 0x852, "NCT6795D.FAN9"),
        };

        /// <summary>
        /// Stores the known flow descriptors entries used by this component.
        /// </summary>
        private static readonly FlowDescriptor[] s_flowDescriptors =
        {
            new("Water Flow", WaterFlowCounterRegister, "NCT6795D.FLOW1"),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardChipDevice chip)
        {
            switch (chip.Identity.Chip)
            {
                case MainboardChipModel.NuvotonNCT6776F:
                case MainboardChipModel.NuvotonNCT6779D:
                case MainboardChipModel.NuvotonNCT6791D:
                case MainboardChipModel.NuvotonNCT6792D:
                case MainboardChipModel.NuvotonNCT6792DA:
                case MainboardChipModel.NuvotonNCT67xx:
                case MainboardChipModel.NuvotonNCT6793D:
                case MainboardChipModel.NuvotonNCT6795D:
                case MainboardChipModel.NuvotonNCT6796D:
                case MainboardChipModel.NuvotonNCT6796DR:
                case MainboardChipModel.NuvotonNCT6796DS:
                case MainboardChipModel.NuvotonNCT6797D:
                case MainboardChipModel.NuvotonNCT6798D:
                case MainboardChipModel.NuvotonNCT6799D:
                case MainboardChipModel.NuvotonNCT5584D:
                case MainboardChipModel.NuvotonNCT5585D:
                case MainboardChipModel.NuvotonNCT6701D:
                    return true;

                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        public override IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            AddVoltageReadings(access, readings, chip, s_voltageDescriptors);
            AddExtendedVoltageReadings(access, readings, chip, s_extendedVoltageDescriptors);

            AddSignedByteTemperatureReadings(access, readings, chip, GetTemperatureDescriptors(chip.Identity.Chip));

            AddFanReadings(access, readings, chip, s_fanDescriptors);
            AddExtendedFanReadings(access, readings, chip, s_extendedFanDescriptors);

            if (SupportsWaterFlowRegister(chip.Identity.Chip))
            {
                AddFlowReadings(access, readings, chip, s_flowDescriptors);
            }

            return readings;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves temperature descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested temperature descriptors entries.</returns>
        private static IReadOnlyList<TemperatureDescriptor> GetTemperatureDescriptors(MainboardChipModel chip)
        {
            // Nuvoton revisions reuse most registers but differ in temperature-channel layout;
            // select the descriptor table by exact detected chip model.
            switch (chip)
            {
                case MainboardChipModel.NuvotonNCT6701D:
                    return s_nct6701TemperatureDescriptors;

                case MainboardChipModel.NuvotonNCT5584D:
                case MainboardChipModel.NuvotonNCT5585D:
                    return s_nct5584TemperatureDescriptors;

                case MainboardChipModel.NuvotonNCT6796D:
                case MainboardChipModel.NuvotonNCT6796DR:
                case MainboardChipModel.NuvotonNCT6796DS:
                case MainboardChipModel.NuvotonNCT6799D:
                    return s_tsiNct679xTemperatureDescriptors;

                case MainboardChipModel.NuvotonNCT6797D:
                    return s_nct6797TemperatureDescriptors;

                case MainboardChipModel.NuvotonNCT6791D:
                case MainboardChipModel.NuvotonNCT6792D:
                case MainboardChipModel.NuvotonNCT6792DA:
                case MainboardChipModel.NuvotonNCT6793D:
                case MainboardChipModel.NuvotonNCT6795D:
                case MainboardChipModel.NuvotonNCT6798D:
                case MainboardChipModel.NuvotonNCT67xx:
                    return s_extendedNct679xTemperatureDescriptors;

                default:
                    return s_baseTemperatureDescriptors;
            }
        }

        /// <summary>
        /// Determines whether water flow register.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SupportsWaterFlowRegister(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.NuvotonNCT6795D:
                case MainboardChipModel.NuvotonNCT6796D:
                case MainboardChipModel.NuvotonNCT6796DR:
                case MainboardChipModel.NuvotonNCT6796DS:
                case MainboardChipModel.NuvotonNCT6797D:
                case MainboardChipModel.NuvotonNCT6798D:
                case MainboardChipModel.NuvotonNCT6799D:
                case MainboardChipModel.NuvotonNCT67xx:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Adds extended voltage readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddExtendedVoltageReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<ExtendedVoltageDescriptor> descriptors)
        {
            // Read and scale every extended NCT6795D voltage channel described for this revision.
            foreach (var descriptor in descriptors)
            {
                var     high  = ReadRuntimeRegister(access, chip.Index, descriptor.Register              );
                var     low   = ReadRuntimeRegister(access, chip.Index, (ushort)(descriptor.Register + 1));
                var     raw   = (uint)((high << 8) | low);
                double? value = null;

                if (high != 0 && high != 0xFF)
                {
                    value = (((low >> 6) & 0x03) + (4 * high)) * 0.002;
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Voltage, descriptor.SensorID, descriptor.Name, descriptor.Register, raw, value, HardwareUnits.Volts));
            }
        }

        /// <summary>
        /// Adds extended fan readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddExtendedFanReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<ExtendedFanDescriptor> descriptors)
        {
            // Decode every extended NCT6795D fan counter into a stable speed reading.
            foreach (var descriptor in descriptors)
            {
                var     high    = ReadRuntimeRegister(access, chip.Index, descriptor.Register              );
                var     low     = ReadRuntimeRegister(access, chip.Index, (ushort)(descriptor.Register + 1));
                var     counter = (ushort)((high << 5) | (low >> 3));
                double? rpm     = null;

                if (counter != 0 && counter <= 0x1FF7)
                {
                    rpm = FanCounterClock / counter;
                }

                var raw = (uint)((high << 8) | low);

                readings.Add(CreateReading(chip, MainboardSensorType.Fan, descriptor.SensorID, descriptor.Name, descriptor.Register, raw, rpm, HardwareUnits.RevolutionsPerMinute));
            }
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

        /// <summary>
        /// Represents extended fan descriptor data.
        /// </summary>
        readonly struct ExtendedFanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ExtendedFanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public ExtendedFanDescriptor(string name, ushort register, string sensorID)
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
