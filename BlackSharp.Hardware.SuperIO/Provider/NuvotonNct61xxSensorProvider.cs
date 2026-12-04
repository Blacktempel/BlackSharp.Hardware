// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides Nuvoton NCT61xx sensor services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class NuvotonNct61xxSensorProvider : NuvotonSensorProviderBase
    {
        #region Fields

        /// <summary>
        /// Defines the fixed direct fan minimum valid RPM value used by this component.
        /// </summary>
        private const ushort DirectFanMinimumValidRpm = 0x00A5;

        /// <summary>
        /// Defines the fixed direct fan invalid RPM value used by this component.
        /// </summary>
        private const ushort DirectFanInvalidRpm      = 0x4CB8;

        /// <summary>
        /// Stores the known NCT6106 voltage descriptors entries used by this component.
        /// </summary>
        private static readonly VoltageDescriptor[] s_nct6106VoltageDescriptors =
        {
            new("Vcore", 0x000, sensorID: "NCT61XX.VCORE"),
            new("VIN0" , 0x001, sensorID: "NCT61XX.VIN0" ),
            new("AVSB" , 0x002, 2.0, sensorID: "NCT61XX.AVSB"),
            new("3VCC" , 0x003, 2.0, sensorID: "NCT61XX.3VCC"),
            new("VIN1" , 0x004, sensorID: "NCT61XX.VIN1" ),
            new("VIN2" , 0x005, sensorID: "NCT61XX.VIN2" ),
            new("3VSB" , 0x007, 2.0, sensorID: "NCT61XX.3VSB"),
            new("VBAT" , 0x008, 2.0, sensorID: "NCT61XX.VBAT"),
            new("V10"  , 0x009, sensorID: "NCT61XX.V10"  ),
        };

        /// <summary>
        /// Stores the known NCT6116 voltage descriptors entries used by this component.
        /// </summary>
        private static readonly VoltageDescriptor[] s_nct6116VoltageDescriptors =
        {
            new("Vcore", 0x000, sensorID: "NCT61XX.VCORE"),
            new("VIN0" , 0x001, sensorID: "NCT61XX.VIN0" ),
            new("AVSB" , 0x002, 2.0, sensorID: "NCT61XX.AVSB"),
            new("3VCC" , 0x003, 2.0, sensorID: "NCT61XX.3VCC"),
            new("VIN1" , 0x004, sensorID: "NCT61XX.VIN1" ),
            new("VIN2" , 0x005, sensorID: "NCT61XX.VIN2" ),
            new("VHIF" , 0x006, sensorID: "NCT61XX.VHIF" ),
            new("3VSB" , 0x007, 2.0, sensorID: "NCT61XX.3VSB"),
            new("VBAT" , 0x008, 2.0, sensorID: "NCT61XX.VBAT"),
            new("VTT"  , 0x009, sensorID: "NCT61XX.VTT"  ),
        };

        /// <summary>
        /// Stores the known NCT6106 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_nct6106TemperatureDescriptors =
        {
            new("Motherboard", 0x010, sensorID: "NCT61XX.TEMP0"),
            new("CPU"        , 0x011, sensorID: "NCT61XX.TEMP1"),
            new("Temp #2"    , 0x012, sensorID: "NCT61XX.TEMP2"),
            new("Temp #3"    , 0x013, sensorID: "NCT61XX.TEMP3"),
            new("Temp #4"    , 0x014, sensorID: "NCT61XX.TEMP4"),
            new("Temp #5"    , 0x015, sensorID: "NCT61XX.TEMP5"),
        };

        /// <summary>
        /// Stores the known NCT6116 temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_nct6116TemperatureDescriptors =
        {
            new("Motherboard", 0x30C, sensorID: "NCT61XX.TEMP0"),
            new("CPU"        , 0x30D, sensorID: "NCT61XX.TEMP1"),
            new("Auxiliary"  , 0x30E, sensorID: "NCT61XX.TEMP2"),
            new("CPU PECI"   , 0x319, sensorID: "NCT61XX.TEMP3"),
        };

        /// <summary>
        /// Stores the known direct fan descriptors entries used by this component.
        /// </summary>
        private static readonly DirectFanDescriptor[] s_directFanDescriptors =
        {
            new("System Fan", 0x030, "NCT61XX.FAN1"),
            new("CPU Fan"   , 0x032, "NCT61XX.FAN2"),
            new("Aux Fan"   , 0x034, "NCT61XX.FAN3"),
            new("Aux Fan #1", 0x036, "NCT61XX.FAN4"),
            new("Aux Fan #2", 0x038, "NCT61XX.FAN5"),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardChipDevice chip)
        {
            switch (chip.Identity.Chip)
            {
                case MainboardChipModel.NuvotonNCT6106D:
                case MainboardChipModel.NuvotonNCT6116D:
                case MainboardChipModel.NuvotonNCT6122D6126D:
                case MainboardChipModel.NuvotonNCT6126D:
                    return true;

                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        public override IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            if (chip.Identity.Chip == MainboardChipModel.NuvotonNCT6106D)
            {
                AddVoltageReadings(access, readings, chip, s_nct6106VoltageDescriptors);

                AddSignedByteTemperatureReadings(access, readings, chip, s_nct6106TemperatureDescriptors);
            }
            else
            {
                AddVoltageReadings(access, readings, chip, s_nct6116VoltageDescriptors);

                AddSignedByteTemperatureReadings(access, readings, chip, s_nct6116TemperatureDescriptors);
            }

            AddDirectFanReadings(access, readings, chip, s_directFanDescriptors);

            return readings;
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds direct fan readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddDirectFanReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<DirectFanDescriptor> descriptors)
        {
            // Read each directly addressed NCT61xx fan counter and publish valid speed values.
            foreach (var descriptor in descriptors)
            {
                var     high = ReadRuntimeRegister(access, chip.Index, descriptor.Register              );
                var     low  = ReadRuntimeRegister(access, chip.Index, (ushort)(descriptor.Register + 1));
                var     raw  = (ushort)((high << 8) | low);
                double? rpm  = null;

                if (raw >= DirectFanMinimumValidRpm && raw != DirectFanInvalidRpm && raw != 0xFFFF)
                {
                    rpm = raw;
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Fan, descriptor.SensorID, descriptor.Name, descriptor.Register, raw, rpm, HardwareUnits.RevolutionsPerMinute));
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents direct fan descriptor data.
        /// </summary>
        readonly struct DirectFanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="DirectFanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public DirectFanDescriptor(string name, ushort register, string sensorID)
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
