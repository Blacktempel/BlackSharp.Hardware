// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Provides the memory voltage decoder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class MemoryVoltageDecoder
    {
        #region Fields

        /// <summary>
        /// Defines the fixed DDR5 profile voltage step value used by this component.
        /// </summary>
        private const double DDR5ProfileVoltageStep = 0.05;

        #endregion

        #region Public

        /// <summary>
        /// Processes decode DDR3 module voltages for the memory voltage decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode DDR3 module voltages.</param>
        /// <returns>The decode DDR3 module voltages entries.</returns>
        public static IReadOnlyList<MemoryVoltageData> DecodeDDR3ModuleVoltages(byte value)
        {
            var result = new List<MemoryVoltageData>
            {
                new MemoryVoltageData(
                    6,
                    MemoryVoltageRail.VDD,
                    1.5,
                    (value & 0x01) == 0
                        ? MemoryVoltageCapability.Operable | MemoryVoltageCapability.Endurant
                        : MemoryVoltageCapability.Endurant,
                    value),
            };

            if ((value & 0x02) != 0)
            {
                result.Add(new MemoryVoltageData(6, MemoryVoltageRail.VDD, 1.35, MemoryVoltageCapability.Operable, value));
            }

            if ((value & 0x04) != 0)
            {
                result.Add(new MemoryVoltageData(6, MemoryVoltageRail.VDD, 1.25, MemoryVoltageCapability.Operable, value));
            }

            return result;
        }

        /// <summary>
        /// Processes decode DDR4 module voltages for the memory voltage decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode DDR4 module voltages.</param>
        /// <returns>The decode DDR4 module voltages entries.</returns>
        public static IReadOnlyList<MemoryVoltageData> DecodeDDR4ModuleVoltages(byte value)
        {
            var capabilities = MemoryVoltageCapability.None;

            if ((value & 0x01) != 0)
            {
                capabilities |= MemoryVoltageCapability.Operable;
            }

            if ((value & 0x02) != 0)
            {
                capabilities |= MemoryVoltageCapability.Endurant;
            }

            if (capabilities == MemoryVoltageCapability.None)
            {
                return Array.Empty<MemoryVoltageData>();
            }

            return new[]
            {
                new MemoryVoltageData(11, MemoryVoltageRail.VDD, 1.2, capabilities, value),
            };
        }

        /// <summary>
        /// Processes decode DDR5 base voltages for the memory voltage decoder component.
        /// </summary>
        /// <param name="VDD">The VDD used by the operation.</param>
        /// <param name="VDDQ">The VDDQ used by the operation.</param>
        /// <param name="VPP">The VPP used by the operation.</param>
        /// <returns>The decode DDR5 base voltages entries.</returns>
        public static IReadOnlyList<MemoryVoltageData> DecodeDDR5BaseVoltages(byte VDD, byte VDDQ, byte VPP)
        {
            var result = new List<MemoryVoltageData>();

            AddDDR5BaseVoltage(result, MemoryVoltageRail.VDD , 1.1, 16, VDD );
            AddDDR5BaseVoltage(result, MemoryVoltageRail.VDDQ, 1.1, 17, VDDQ);
            AddDDR5BaseVoltage(result, MemoryVoltageRail.VPP , 1.8, 18, VPP );

            return result;
        }

        /// <summary>
        /// Processes decode DDR5 module voltages for the memory voltage decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The decode DDR5 module voltages entries.</returns>
        public static IReadOnlyList<MemoryVoltageData> DecodeDDR5ModuleVoltages(byte[] SPD)
        {
            if (!ByteArrayExtensions.HasRange(SPD, 16, 3))
            {
                return Array.Empty<MemoryVoltageData>();
            }

            var result = new List<MemoryVoltageData>();

            result.AddRange(DecodeDDR5BaseVoltages(SPD[16], SPD[17], SPD[18]));

            AddDDR5VoltageRegulators(result, SPD);

            return result;
        }

        /// <summary>
        /// Creates DDR5 profile voltage.
        /// </summary>
        /// <param name="spdByteOffset">The SPD byte offset used by the operation.</param>
        /// <param name="rail">The rail used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>A new DDR5 profile voltage instance.</returns>
        public static MemoryVoltageData CreateDDR5ProfileVoltage(int spdByteOffset, MemoryVoltageRail rail, byte rawValue)
        {
            return new MemoryVoltageData(
                spdByteOffset,
                rail,
                DecodeDDR5ProfileVoltage(rawValue),
                MemoryVoltageCapability.Nominal,
                rawValue);
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds DDR5 base voltage.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="rail">The rail used by the operation.</param>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <param name="byteOffset">The byte offset used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void AddDDR5BaseVoltage(
            List<MemoryVoltageData> result,
            MemoryVoltageRail rail,
            double voltage,
            int byteOffset,
            byte rawValue)
        {
            var capabilities = MemoryVoltageCapability.None;

            // DDR3 advertises voltage support with active-low bit groups. A cleared group means the module supports that
            // voltage for the corresponding nominal, operable or endurant range.
            if ((rawValue & 0xF0) == 0)
            {
                capabilities |= MemoryVoltageCapability.Nominal;
            }

            if ((rawValue & 0x0C) == 0)
            {
                capabilities |= MemoryVoltageCapability.Operable;
            }

            if ((rawValue & 0x03) == 0)
            {
                capabilities |= MemoryVoltageCapability.Endurant;
            }

            if (capabilities == MemoryVoltageCapability.None)
            {
                return;
            }

            result.Add(new MemoryVoltageData(byteOffset, rail, voltage, capabilities, rawValue));
        }

        /// <summary>
        /// Processes decode DDR5 profile voltage for the memory voltage decoder component.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The value produced by decode DDR5 profile voltage.</returns>
        private static double DecodeDDR5ProfileVoltage(byte rawValue)
        {
            return ((rawValue >> 5) & 0x03) + (rawValue & 0x1F) * DDR5ProfileVoltageStep;
        }

        /// <summary>
        /// Adds DDR5 voltage regulators.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="SPD">The SPD used by the operation.</param>
        private static void AddDDR5VoltageRegulators(List<MemoryVoltageData> result, byte[] SPD)
        {
            const int firstRegulatorDescriptorOffset = 334;
            const int regulatorDescriptorStride      = 4;
            const int regulatorCount                 = 4;

            // Decode each on-module regulator descriptor and its supplied rail capabilities.
            for (int regulatorIndex = 0; regulatorIndex < regulatorCount; ++regulatorIndex)
            {
                // Each four-byte descriptor identifies one on-module regulator and the rails it supplies. Disabled
                // descriptors remain reserved and are intentionally skipped.
                int descriptorOffset = firstRegulatorDescriptorOffset + regulatorIndex * regulatorDescriptorStride;

                if (!ByteArrayExtensions.HasRange(SPD, descriptorOffset, 1))
                {
                    return;
                }

                byte descriptor = SPD[descriptorOffset];

                if ((descriptor & 0x80) == 0)
                {
                    continue;
                }

                var suppliedRails = new List<MemoryVoltageRail>();

                AddSuppliedRail(suppliedRails, descriptor, 0x01, MemoryVoltageRail.VDD1 );
                AddSuppliedRail(suppliedRails, descriptor, 0x02, MemoryVoltageRail.VDD2H);
                AddSuppliedRail(suppliedRails, descriptor, 0x04, MemoryVoltageRail.VDD2L);
                AddSuppliedRail(suppliedRails, descriptor, 0x08, MemoryVoltageRail.VDD2 );
                AddSuppliedRail(suppliedRails, descriptor, 0x10, MemoryVoltageRail.VDDQ );

                result.Add(
                    new MemoryVoltageData(
                        descriptorOffset,
                        MemoryVoltageRail.Unknown,
                        null,
                        MemoryVoltageCapability.Present,
                        descriptor,
                        MemoryVoltageDataKind.RegulatorSourcing,
                        regulatorIndex,
                        suppliedRails));
            }
        }

        /// <summary>
        /// Adds supplied rail.
        /// </summary>
        /// <param name="suppliedRails">The supplied rails used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="mask">The mask used by the operation.</param>
        /// <param name="rail">The rail used by the operation.</param>
        private static void AddSuppliedRail(
            List<MemoryVoltageRail> suppliedRails,
            byte descriptor,
            byte mask,
            MemoryVoltageRail rail)
        {
            if ((descriptor & mask) != 0)
            {
                suppliedRails.Add(rail);
            }
        }

        #endregion
    }
}
