// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides Winbond sensor services to the hardware monitoring pipeline.
    /// </summary>
    public class WinbondSensorProvider : NuvotonSensorProviderBase
    {
        #region Fields

        /// <summary>
        /// Stores the known voltage descriptors entries used by this component.
        /// </summary>
        private static readonly VoltageDescriptor[] s_voltageDescriptors = CreateVoltageDescriptors();

        /// <summary>
        /// Stores the known temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_temperatureDescriptors =
        {
            new("Temperature #1", 0x027, sensorID: "WINBOND.TEMP1"),
            new("Temperature #2", 0x150, sensorID: "WINBOND.TEMP2"),
            new("Temperature #3", 0x250, sensorID: "WINBOND.TEMP3"),
        };

        /// <summary>
        /// Stores the known legacy fan descriptors entries used by this component.
        /// </summary>
        private static readonly LegacyFanDescriptor[] s_legacyFanDescriptors =
        {
            new("Fan #1", 0x28, 0x47, 4, 0x5D, 5, "WINBOND.FAN1"),
            new("Fan #2", 0x29, 0x47, 6, 0x5D, 6, "WINBOND.FAN2"),
            new("Fan #3", 0x2A, 0x4B, 6, 0x5D, 7, "WINBOND.FAN3"),
        };

        /// <summary>
        /// Stores the known extended legacy fan descriptors entries used by this component.
        /// </summary>
        private static readonly LegacyFanDescriptor[] s_extendedLegacyFanDescriptors =
        {
            new("Fan #1", 0x28 , 0x47, 4, 0x5D, 5, "WINBOND.FAN1"),
            new("Fan #2", 0x29 , 0x47, 6, 0x5D, 6, "WINBOND.FAN2"),
            new("Fan #3", 0x2A , 0x4B, 6, 0x5D, 7, "WINBOND.FAN3"),
            new("Fan #4", 0x3F , 0x59, 0, 0x4C, 7, "WINBOND.FAN4"),
            new("Fan #5", 0x553, 0x59, 2, 0x59, 7, "WINBOND.FAN5"),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Vendor == MainboardChipVendor.NuvotonWinbond
                && IsWinbondHardwareMonitorChip(chip.Identity.Chip);
        }

        /// <inheritdoc/>
        public override IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            AddVoltageReadings(access, readings, chip, s_voltageDescriptors);

            AddSignedByteTemperatureReadings(access, readings, chip, s_temperatureDescriptors);

            AddLegacyFanReadings(access, readings, chip, GetLegacyFanDescriptors(chip.Identity.Chip));

            return readings;
        }

        #endregion

        #region Protected

        /// <summary>
        /// Determines whether extended fan channels.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool SupportsExtendedFanChannels(MainboardChipModel chip)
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
        /// Creates voltage descriptors.
        /// </summary>
        /// <returns>The newly created voltage descriptors entries.</returns>
        private static VoltageDescriptor[] CreateVoltageDescriptors()
        {
            ushort[] registers =
            {
                0x020, 0x021, 0x022, 0x023, 0x024,
                0x025, 0x026, 0x550, 0x551,
            };

            var descriptors = new VoltageDescriptor[registers.Length];

            for (int i = 0; i < descriptors.Length; ++i)
            {
                descriptors[i] = new VoltageDescriptor($"VIN{i}", registers[i], sensorID: $"WINBOND.VIN{i}");
            }

            return descriptors;
        }

        /// <summary>
        /// Adds legacy fan readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddLegacyFanReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<LegacyFanDescriptor> descriptors)
        {
            // Read and decode every legacy fan channel described for this Winbond model.
            foreach (var descriptor in descriptors)
            {
                try
                {
                    var counter = ReadRuntimeRegister(access, chip.Index, descriptor.CounterRegister);
                    var divisor = ReadFanDivisor(access, chip.Index, descriptor);

                    if (!counter.HasValue || !divisor.HasValue)
                    {
                        continue;
                    }

                    var     raw = (uint)((divisor.Value << 8) | counter.Value);
                    double? rpm = null;

                    if (counter != 0 && counter != 0xFF && divisor != 0)
                    {
                        rpm = FanCounterClock / (counter.Value * divisor.Value);
                    }

                    readings.Add(CreateReading(chip, MainboardSensorType.Fan, descriptor.SensorID, descriptor.Name, descriptor.CounterRegister, raw, rpm, HardwareUnits.RevolutionsPerMinute));
                }
                catch
                {
                    // Keep older SuperIO revisions readable even if an extended fan register is not implemented.
                }
            }
        }

        /// <summary>
        /// Retrieves legacy fan descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested legacy fan descriptors entries.</returns>
        private static IReadOnlyList<LegacyFanDescriptor> GetLegacyFanDescriptors(MainboardChipModel chip)
        {
            return SupportsExtendedFanChannels(chip) ? s_extendedLegacyFanDescriptors : s_legacyFanDescriptors;
        }

        /// <summary>
        /// Reads fan divisor from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>The fan divisor value read from the underlying device or platform.</returns>
        private static int? ReadFanDivisor(IMainboardChipAccess access, uint chipIndex, LegacyFanDescriptor descriptor)
        {
            var divisorRegister = ReadRuntimeRegister(access, chipIndex, descriptor.DivisorRegister);

            if (!divisorRegister.HasValue)
            {
                return null;
            }

            var divisorBits = (divisorRegister.Value >> descriptor.DivisorShift) & 0x03;

            if (descriptor.ExtendedDivisorRegister != 0)
            {
                var extendedDivisor = ReadRuntimeRegister(access, chipIndex, descriptor.ExtendedDivisorRegister);

                if (!extendedDivisor.HasValue)
                {
                    return null;
                }

                divisorBits |= ((extendedDivisor.Value >> descriptor.ExtendedDivisorShift) & 0x01) << 2;
            }

            return 1 << divisorBits;
        }

        /// <summary>
        /// Determines whether Winbond hardware monitor chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsWinbondHardwareMonitorChip(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.WinbondW83781D:
                case MainboardChipModel.WinbondW83781D1100:
                case MainboardChipModel.WinbondW83627HF2100:
                case MainboardChipModel.WinbondW83782D:
                case MainboardChipModel.WinbondW83783S:
                case MainboardChipModel.WinbondW83627HF:
                case MainboardChipModel.WinbondW83977EF:
                case MainboardChipModel.WinbondW83L517D:
                case MainboardChipModel.WinbondW83697HF:
                case MainboardChipModel.WinbondW83697UF:
                case MainboardChipModel.WinbondW83697SF:
                case MainboardChipModel.WinbondW83637HF:
                case MainboardChipModel.WinbondW83L518D:
                case MainboardChipModel.WinbondW83L519D:
                case MainboardChipModel.WinbondW83791SD:
                case MainboardChipModel.WinbondW83791SG:
                case MainboardChipModel.WinbondW83795G:
                case MainboardChipModel.WinbondW83792D:
                case MainboardChipModel.WinbondW83793G:
                case MainboardChipModel.WinbondW83637HF8000:
                case MainboardChipModel.WinbondW83627THF:
                case MainboardChipModel.WinbondW83687THF:
                case MainboardChipModel.WinbondW83627EHF:
                case MainboardChipModel.WinbondW83627EHG:
                case MainboardChipModel.WinbondW967FAF:
                case MainboardChipModel.WinbondW83977AFGA:
                case MainboardChipModel.WinbondW83977TF:
                case MainboardChipModel.WinbondW83977ATF:
                case MainboardChipModel.WinbondW83627DHG:
                case MainboardChipModel.WinbondW83627UHG:
                case MainboardChipModel.WinbondW83667HGA:
                case MainboardChipModel.WinbondW83627DHGP:
                case MainboardChipModel.WinbondW83667HGB:
                case MainboardChipModel.WinbondW83676:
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
        /// Represents legacy fan descriptor data.
        /// </summary>
        readonly struct LegacyFanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="LegacyFanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="counterRegister">The counter register used by the operation.</param>
            /// <param name="divisorRegister">The divisor register used by the operation.</param>
            /// <param name="divisorShift">The divisor shift used by the operation.</param>
            /// <param name="extendedDivisorRegister">The extended divisor register used by the operation.</param>
            /// <param name="extendedDivisorShift">The extended divisor shift used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            public LegacyFanDescriptor(
                string name,
                ushort counterRegister,
                ushort divisorRegister,
                int divisorShift,
                ushort extendedDivisorRegister,
                int extendedDivisorShift,
                string sensorID)
            {
                Name                    = name;
                CounterRegister         = counterRegister;
                DivisorRegister         = divisorRegister;
                DivisorShift            = divisorShift;
                ExtendedDivisorRegister = extendedDivisorRegister;
                ExtendedDivisorShift    = extendedDivisorShift;
                SensorID                = sensorID;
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
            /// Gets the extended divisor register.
            /// </summary>
            public ushort ExtendedDivisorRegister { get; }

            /// <summary>
            /// Gets the extended divisor shift.
            /// </summary>
            public int ExtendedDivisorShift { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        #endregion
    }
}
