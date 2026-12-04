// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides ITE sensor services to the hardware monitoring pipeline.
    /// </summary>
    public class IteSensorProvider : NuvotonSensorProviderBase
    {
        #region Fields

        /// <summary>
        /// Identifies the IT8720F configuration register that selects the internal voltage inputs.
        /// </summary>
        private const byte IT8720FVoltageRoutingRegister = 0x2C;

        /// <summary>
        /// Identifies the routing bit that connects VIN7 to the internal standby rail divider.
        /// </summary>
        private const byte IT8720FStandbyVoltageRoutingMask = 1 << 1;

        /// <summary>
        /// Identifies the voltage input that has no external pin on the IT8720F.
        /// </summary>
        private const int IT8720FStandbyVoltageInput = 7;

        /// <summary>
        /// Stores the known voltage registers entries used by this component.
        /// </summary>
        private static readonly ushort[] s_voltageRegisters =
        {
            0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2F, 0x2C, 0x2D, 0x2E
        };

        /// <summary>
        /// Stores the known primary fan descriptors entries used by this component.
        /// </summary>
        private static readonly IteFanDescriptor[] s_primaryFanDescriptors =
        {
            new("Fan #1", 0x0D, 0x18, "ITE.FAN1"),
            new("Fan #2", 0x0E, 0x19, "ITE.FAN2"),
            new("Fan #3", 0x0F, 0x1A, "ITE.FAN3"),
        };

        /// <summary>
        /// Stores the known extended fan descriptors entries used by this component.
        /// </summary>
        private static readonly IteFanDescriptor[] s_extendedFanDescriptors =
        {
            new("Fan #1", 0x0D, 0x18, "ITE.FAN1"),
            new("Fan #2", 0x0E, 0x19, "ITE.FAN2"),
            new("Fan #3", 0x0F, 0x1A, "ITE.FAN3"),
            new("Fan #4", 0x80, 0x81, "ITE.FAN4", 0x0C, 1 << 4),
            new("Fan #5", 0x82, 0x83, "ITE.FAN5", 0x0C, 1 << 5),
            new("Fan #6", 0x4C, 0x4D, "ITE.FAN6", 0x0C, 1 << 2),
        };

        /// <summary>
        /// Stores the known extended fan descriptors with alternate sixth fan entries used by this component.
        /// </summary>
        private static readonly IteFanDescriptor[] s_extendedFanDescriptorsWithAlternateSixthFan =
        {
            new("Fan #1", 0x0D, 0x18, "ITE.FAN1"),
            new("Fan #2", 0x0E, 0x19, "ITE.FAN2"),
            new("Fan #3", 0x0F, 0x1A, "ITE.FAN3"),
            new("Fan #4", 0x80, 0x81, "ITE.FAN4", 0x0C, 1 << 4),
            new("Fan #5", 0x82, 0x83, "ITE.FAN5", 0x0C, 1 << 5),
            new("Fan #6", 0x93, 0x94, "ITE.FAN6", 0x0B, 1 << 3),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Vendor == MainboardChipVendor.Ite && IsIteHardwareMonitorChip(chip.Identity.Chip);
        }

        /// <inheritdoc/>
        public override IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            var voltageDescriptors = CreateVoltageDescriptors(access, chip);

            AddVoltageReadings(access, readings, chip, voltageDescriptors, GetIteVoltageGain(chip.Identity.Chip));

            AddSignedByteTemperatureReadings(access, readings, chip, CreateTemperatureDescriptors(chip.Identity.Chip));

            AddIteFanReadings(access, readings, chip, GetIteFanDescriptors(chip.Identity.Chip));

            return readings;
        }

        #endregion

        #region Protected

        /// <summary>
        /// Determines whether ITE extended fan channels.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected static bool SupportsIteExtendedFanChannels(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT8603F:
                case MainboardChipModel.IteIT8606E:
                case MainboardChipModel.IteIT8607E:
                case MainboardChipModel.IteIT8613E:
                case MainboardChipModel.IteIT8617F:
                case MainboardChipModel.IteIT8620E:
                case MainboardChipModel.IteIT8622E:
                case MainboardChipModel.IteIT8623E:
                case MainboardChipModel.IteIT8625E:
                case MainboardChipModel.IteIT8626E:
                case MainboardChipModel.IteIT8628E:
                case MainboardChipModel.IteIT8631E:
                case MainboardChipModel.IteIT8632E:
                case MainboardChipModel.IteIT8637E:
                case MainboardChipModel.IteIT8638F:
                case MainboardChipModel.IteIT8655E:
                case MainboardChipModel.IteIT8661E:
                case MainboardChipModel.IteIT8665E:
                case MainboardChipModel.IteIT8686E:
                case MainboardChipModel.IteIT8688E:
                case MainboardChipModel.IteIT8689E:
                case MainboardChipModel.IteIT8696E:
                case MainboardChipModel.IteIT8698E:
                case MainboardChipModel.IteIT87952EIT87953E:
                case MainboardChipModel.IteIT8790E:
                case MainboardChipModel.IteIT8791E:
                case MainboardChipModel.IteIT8792E:
                case MainboardChipModel.IteIT8795E:
                case MainboardChipModel.IteIT8799F:
                    return true;

                default:
                    return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates descriptors for the voltage inputs available on the chip.
        /// </summary>
        /// <param name="access">The register access used to read the chip configuration.</param>
        /// <param name="chip">The detected hardware chip.</param>
        /// <returns>The available voltage input descriptors.</returns>
        private static VoltageDescriptor[] CreateVoltageDescriptors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var voltageCount = GetIteVoltageCount(chip.Identity.Chip);

            var skipStandbyVoltage = chip.Identity.Chip == MainboardChipModel.IteIT8720F
                                  && !HasIT8720FStandbyVoltageInput(access, chip);

            var descriptors        = new VoltageDescriptor[skipStandbyVoltage ? voltageCount - 1 : voltageCount];

            // Add each available voltage input with its original register and sensor ID.
            for (int i = 0; i < descriptors.Length; ++i)
            {
                var input = skipStandbyVoltage && i >= IT8720FStandbyVoltageInput ? i + 1 : i;

                descriptors[i] = new VoltageDescriptor($"VIN{input}", s_voltageRegisters[input], sensorID: $"ITE.VIN{input}");
            }

            return descriptors;
        }

        /// <summary>
        /// Checks whether the IT8720F routes the standby rail to VIN7.
        /// </summary>
        /// <param name="access">The register access used to read the chip configuration.</param>
        /// <param name="chip">The detected IT8720F chip.</param>
        /// <returns><see langword="true"/> if the standby voltage input is connected; otherwise, <see langword="false"/>.</returns>
        private static bool HasIT8720FStandbyVoltageInput(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            return access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Configuration, IT8720FVoltageRoutingRegister,
                       0, MainboardChipRegisterAccessFlags.None, out var routing, out _)
                && (routing & IT8720FStandbyVoltageRoutingMask) != 0;
        }

        /// <summary>
        /// Creates temperature descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The newly created temperature descriptors entries.</returns>
        private static TemperatureDescriptor[] CreateTemperatureDescriptors(MainboardChipModel chip)
        {
            var descriptors = new TemperatureDescriptor[GetIteTemperatureCount(chip)];

            for (int i = 0; i < descriptors.Length; ++i)
            {
                descriptors[i] = new TemperatureDescriptor($"Temperature #{i + 1}", (ushort)(0x29 + i), sensorID: $"ITE.TEMP{i + 1}");
            }

            return descriptors;
        }

        /// <summary>
        /// Retrieves ITE fan descriptors.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested ITE fan descriptors entries.</returns>
        private static IReadOnlyList<IteFanDescriptor> GetIteFanDescriptors(MainboardChipModel chip)
        {
            if (!SupportsIteExtendedFanChannels(chip))
            {
                return s_primaryFanDescriptors;
            }

            return UsesIteAlternateSixthFanTachometer(chip)
                 ? s_extendedFanDescriptorsWithAlternateSixthFan
                 : s_extendedFanDescriptors;
        }

        /// <summary>
        /// Adds ITE fan readings.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        private static void AddIteFanReadings(
            IMainboardChipAccess access,
            List<MainboardSensorReading> readings,
            MainboardChipDevice chip,
            IReadOnlyList<IteFanDescriptor> descriptors)
        {
            // Read each ITE fan channel with the register width and divisor defined by its descriptor.
            foreach (var descriptor in descriptors)
            {
                double? rpm     = null;
                ushort  counter = 0;

                if (descriptor.EnableRegister == 0 || IsIteFanTachometerEnabled(access, chip, descriptor))
                {
                    var low  = ReadRuntimeRegister(access, chip.Index, descriptor.LowRegister );
                    var high = ReadRuntimeRegister(access, chip.Index, descriptor.HighRegister);

                    counter = (ushort)((high << 8) | low);

                    if (counter > 0x3F && counter < 0xFFFF)
                    {
                        rpm = FanCounterClock / (counter * 2.0);
                    }
                }

                readings.Add(CreateReading(chip, MainboardSensorType.Fan, descriptor.SensorID, descriptor.Name, descriptor.LowRegister, counter, rpm, HardwareUnits.RevolutionsPerMinute));
            }
        }

        /// <summary>
        /// Determines whether ITE fan tachometer enabled.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIteFanTachometerEnabled(IMainboardChipAccess access, MainboardChipDevice chip, IteFanDescriptor descriptor)
        {
            var modes = ReadRuntimeRegister(access, chip.Index, descriptor.EnableRegister);

            return (modes & descriptor.EnableMask) != 0;
        }

        /// <summary>
        /// Retrieves ITE voltage count.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested ITE voltage count.</returns>
        private static int GetIteVoltageCount(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT8613E:
                case MainboardChipModel.IteIT8628E:
                case MainboardChipModel.IteIT8686E:
                case MainboardChipModel.IteIT8689E:
                case MainboardChipModel.IteIT8696E:
                    return 10;
                case MainboardChipModel.IteIT8625E:
                    return 7;
                case MainboardChipModel.IteIT8688E:
                    return 11;
                default:
                    return 9;
            }
        }

        /// <summary>
        /// Retrieves ITE temperature count.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested ITE temperature count.</returns>
        private static int GetIteTemperatureCount(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT8613E:
                    return 4;
                case MainboardChipModel.IteIT8628E:
                case MainboardChipModel.IteIT8655E:
                case MainboardChipModel.IteIT8665E:
                case MainboardChipModel.IteIT8686E:
                case MainboardChipModel.IteIT8688E:
                case MainboardChipModel.IteIT8689E:
                case MainboardChipModel.IteIT8696E:
                    return 6;
                case MainboardChipModel.IteIT8631E:
                case MainboardChipModel.IteIT8638F:
                    return 2;
                default:
                    return 3;
            }
        }

        /// <summary>
        /// Retrieves ITE voltage gain.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested ITE voltage gain.</returns>
        private static double GetIteVoltageGain(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.IteIT8613E:
                case MainboardChipModel.IteIT8620E:
                case MainboardChipModel.IteIT8628E:
                case MainboardChipModel.IteIT8631E:
                case MainboardChipModel.IteIT8638F:
                case MainboardChipModel.IteIT8721F:
                case MainboardChipModel.IteIT8728F:
                case MainboardChipModel.IteIT8771F:
                case MainboardChipModel.IteIT8772F:
                case MainboardChipModel.IteIT8686E:
                case MainboardChipModel.IteIT8688E:
                case MainboardChipModel.IteIT8689E:
                case MainboardChipModel.IteIT8696E:
                    return 0.012;
                case MainboardChipModel.IteIT8625E:
                case MainboardChipModel.IteIT8792E:
                case MainboardChipModel.IteIT87952EIT87953E:
                    return 0.011;
                case MainboardChipModel.IteIT8655E:
                case MainboardChipModel.IteIT8665E:
                    return 0.0109;
                default:
                    return 0.016;
            }
        }

        /// <summary>
        /// Processes uses ITE alternate sixth fan tachometer for the ITE sensor component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool UsesIteAlternateSixthFanTachometer(MainboardChipModel chip)
        {
            return chip == MainboardChipModel.IteIT8625E || chip == MainboardChipModel.IteIT8665E;
        }

        /// <summary>
        /// Determines whether ITE hardware monitor chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIteHardwareMonitorChip(MainboardChipModel chip)
        {
            // ITE also manufactures controller variants without the environmental-monitoring register block.
            // Keep this as an explicit allowlist so newly discovered IDs are not probed optimistically.
            switch (chip)
            {
                case MainboardChipModel.IteIT8603F:
                case MainboardChipModel.IteIT8606E:
                case MainboardChipModel.IteIT8607E:
                case MainboardChipModel.IteIT8613E:
                case MainboardChipModel.IteIT8617F:
                case MainboardChipModel.IteIT8620E:
                case MainboardChipModel.IteIT8622E:
                case MainboardChipModel.IteIT8623E:
                case MainboardChipModel.IteIT8625E:
                case MainboardChipModel.IteIT8626E:
                case MainboardChipModel.IteIT8628E:
                case MainboardChipModel.IteIT8631E:
                case MainboardChipModel.IteIT8632E:
                case MainboardChipModel.IteIT8637E:
                case MainboardChipModel.IteIT8638F:
                case MainboardChipModel.IteIT8655E:
                case MainboardChipModel.IteIT8661E:
                case MainboardChipModel.IteIT8665E:
                case MainboardChipModel.IteIT8686E:
                case MainboardChipModel.IteIT8688E:
                case MainboardChipModel.IteIT8689E:
                case MainboardChipModel.IteIT87952EIT87953E:
                case MainboardChipModel.IteIT8696E:
                case MainboardChipModel.IteIT8698E:
                case MainboardChipModel.IteIT8702F:
                case MainboardChipModel.IteIT8705:
                case MainboardChipModel.IteIT8706R:
                case MainboardChipModel.IteIT8708F:
                case MainboardChipModel.IteIT8710F:
                case MainboardChipModel.IteIT8711F:
                case MainboardChipModel.IteIT8712F:
                case MainboardChipModel.IteIT8716F:
                case MainboardChipModel.IteIT8718F:
                case MainboardChipModel.IteIT8720F:
                case MainboardChipModel.IteIT8721F:
                case MainboardChipModel.IteIT8722F:
                case MainboardChipModel.IteIT8726F:
                case MainboardChipModel.IteIT8728F:
                case MainboardChipModel.IteIT8731F:
                case MainboardChipModel.IteIT8732F:
                case MainboardChipModel.IteIT8733F:
                case MainboardChipModel.IteIT8736:
                case MainboardChipModel.IteIT8738F:
                case MainboardChipModel.IteIT8739F:
                case MainboardChipModel.IteIT8761E:
                case MainboardChipModel.IteIT8771F:
                case MainboardChipModel.IteIT8772F:
                case MainboardChipModel.IteIT8781F:
                case MainboardChipModel.IteIT8782F:
                case MainboardChipModel.IteIT8783F:
                case MainboardChipModel.IteIT8785F:
                case MainboardChipModel.IteIT8786F:
                case MainboardChipModel.IteIT8790E:
                case MainboardChipModel.IteIT8791E:
                case MainboardChipModel.IteIT8792E:
                case MainboardChipModel.IteIT8795E:
                case MainboardChipModel.IteIT8799F:
                    return true;

                default:
                    return false;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents ITE fan descriptor data.
        /// </summary>
        readonly struct IteFanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="IteFanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="lowRegister">The low register used by the operation.</param>
            /// <param name="highRegister">The high register used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="enableRegister">The enable register used by the operation.</param>
            /// <param name="enableMask">The enable mask used by the operation.</param>
            public IteFanDescriptor(
                string name,
                ushort lowRegister,
                ushort highRegister,
                string sensorID,
                ushort enableRegister = 0,
                int enableMask = 0)
            {
                Name           = name;
                LowRegister    = lowRegister;
                HighRegister   = highRegister;
                SensorID       = sensorID;
                EnableRegister = enableRegister;
                EnableMask     = enableMask;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the low register.
            /// </summary>
            public ushort LowRegister { get; }

            /// <summary>
            /// Gets the high register.
            /// </summary>
            public ushort HighRegister { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            /// <summary>
            /// Gets the enable register.
            /// </summary>
            public ushort EnableRegister { get; }

            /// <summary>
            /// Gets the enable mask.
            /// </summary>
            public int EnableMask { get; }

            #endregion
        }

        #endregion
    }
}
