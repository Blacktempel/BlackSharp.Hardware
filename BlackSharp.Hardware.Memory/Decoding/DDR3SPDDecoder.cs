// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Localization;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Provides the DDR3 SPD decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class DDR3SPDDecoder
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of SPD length.
        /// </summary>
        public const int SPDLength = 256;

        /// <summary>
        /// Stores the known fields entries used by this component.
        /// </summary>
        private static readonly SPDFieldDefinition[] s_fields =
        {
            new SPDFieldDefinition(  0,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.NumberOfSPDBytesWrittenDeviceSizeAndCRCCoverage),
            new SPDFieldDefinition(  1,  1, MemoryTextKey.CategoryBase   , HardwareTextKey.SPDRevision                                  , value => SPDDecoderUtilities.DecodeRevision(value[0])           ),
            new SPDFieldDefinition(  2,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.DRAMDeviceType                                 , value => SPDDecoderUtilities.DecodeSPDMemoryType(value[0])      ),
            new SPDFieldDefinition(  3,  1, MemoryTextKey.CategoryBase   , HardwareTextKey.ModuleType                                   , value => DecodeModuleType(value[0])                             ),
            new SPDFieldDefinition(  4,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMDensityAndBanks                           ),
            new SPDFieldDefinition(  5,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMAddressing                                ),
            new SPDFieldDefinition(  6,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.ModuleNominalVoltage                           ),
            new SPDFieldDefinition(  7,  1, MemoryTextKey.CategoryBase   , HardwareTextKey.ModuleOrganization                           ),
            new SPDFieldDefinition(  8,  1, MemoryTextKey.CategoryBase   , HardwareTextKey.ModuleMemoryBusWidth                         ),
            new SPDFieldDefinition(  9,  1, HardwareTextKey.Timings      , MemoryTextKey.FineTimebaseDividendDivisor                    ),
            new SPDFieldDefinition( 10,  1, HardwareTextKey.Timings      , MemoryTextKey.MediumTimebaseDividend                         ),
            new SPDFieldDefinition( 11,  1, HardwareTextKey.Timings      , MemoryTextKey.MediumTimebaseDivisor                          ),
            new SPDFieldDefinition( 12,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumCycleTime                             ),
            new SPDFieldDefinition( 14,  2, HardwareTextKey.Timings      , HardwareTextKey.CASLatenciesSupported                        ),
            new SPDFieldDefinition( 16,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumCASLatencyTime                        ),
            new SPDFieldDefinition( 17,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumWriteRecoveryTime                     ),
            new SPDFieldDefinition( 18,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumRASToCASDelayTime                     ),
            new SPDFieldDefinition( 19,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumActivateToActivateDelayTime           ),
            new SPDFieldDefinition( 20,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumRowPrechargeDelayTime                 ),
            new SPDFieldDefinition( 21,  2, HardwareTextKey.Timings      , HardwareTextKey.MinimumActiveToPrechargeDelayTime            ),
            new SPDFieldDefinition( 23,  2, HardwareTextKey.Timings      , HardwareTextKey.MinimumActiveToActiveRefreshDelayTime        ),
            new SPDFieldDefinition( 25,  2, HardwareTextKey.Timings      , HardwareTextKey.MinimumRefreshRecoveryDelayTime              ),
            new SPDFieldDefinition( 27,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumWriteToReadTime                       ),
            new SPDFieldDefinition( 28,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumReadToPrechargeTime                   ),
            new SPDFieldDefinition( 29,  1, HardwareTextKey.Timings      , HardwareTextKey.MinimumFourActivateWindowTime                ),
            new SPDFieldDefinition( 30,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMOptionalFeatures                          ),
            new SPDFieldDefinition( 31,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMThermalAndRefreshOptions                  ),
            new SPDFieldDefinition( 32,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.ModuleThermalSensor                            ),
            new SPDFieldDefinition( 33,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMDeviceType                                ),
            new SPDFieldDefinition( 34,  5, HardwareTextKey.Timings      , MemoryTextKey.FineTimingOffsets                              ),
            new SPDFieldDefinition( 41,  1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMMaximumActivateCount                      ),
            new SPDFieldDefinition( 60, 57, HardwareTextKey.Module       , MemoryTextKey.ModuleTypeSpecificSection                      ),
            new SPDFieldDefinition(117,  2, HardwareTextKey.Manufacturing, MemoryTextKey.ModuleManufacturerID                           , value => SPDDecoderUtilities.DecodeManufacturerID(value, 0)     ),
            new SPDFieldDefinition(119,  1, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleManufacturingLocation                  ),
            new SPDFieldDefinition(120,  2, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleManufacturingDate                      , value => SPDDecoderUtilities.DecodeManufacturingDate(value, 0)  ),
            new SPDFieldDefinition(122,  4, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleSerialNumber                           , value => SPDDecoderUtilities.DecodeSerialNumber(value, 0, 4)    ),
            new SPDFieldDefinition(126,  2, MemoryTextKey.CategoryBase   , MemoryTextKey.CRC                                            ),
            new SPDFieldDefinition(128, 18, HardwareTextKey.Manufacturing, HardwareTextKey.ModulePartNumber                             , value => StringUtilities.DecodeASCII(value, 0, value.Length)),
            new SPDFieldDefinition(146,  1, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleRevisionCode                           ),
            new SPDFieldDefinition(148,  2, HardwareTextKey.Manufacturing, MemoryTextKey.DRAMManufacturerID                             , value => SPDDecoderUtilities.DecodeManufacturerID(value, 0)     ),
        };

        #endregion

        #region Public

        /// <summary>
        /// Processes decode for the DDR3 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The value produced by decode.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="SPD"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="SPD"/> is invalid.</exception>
        public static MemoryStaticData Decode(byte[] SPD)
        {
            if (SPD == null)
            {
                throw new ArgumentNullException(nameof(SPD));
            }

            if (SPD.Length < SPDLength)
            {
                throw new ArgumentException("A complete DDR3 SPD dump must contain 256 bytes.", nameof(SPD));
            }

            // Decode declarative fields and JEDEC manufacturer continuations separately; the two
            // manufacturer IDs live at different offsets for the module and DRAM supplier.
            var fields               = SPDFieldReader.Read(SPD, s_fields);
            var moduleManufacturerID = SPDDecoderUtilities.DecodeManufacturerID  (SPD, 117);
            var moduleManufacturer   = SPDDecoderUtilities.DecodeManufacturerName(SPD, 117);
            var DRAMManufacturerID   = SPDDecoderUtilities.DecodeManufacturerID  (SPD, 148);
            var DRAMManufacturer     = SPDDecoderUtilities.DecodeManufacturerName(SPD, 148);

            var voltages = MemoryVoltageDecoder.DecodeDDR3ModuleVoltages(SPD[6]);

            var data = new MemoryStaticData
            {
                MemoryType                  = MemoryType.DDR3,
                SPDLength                   = SPDLength,
                SPDMemoryTypeCode           = SPD[2],
                SPDRevision                 = SPDDecoderUtilities.DecodeRevision(SPD[1]),
                ModuleType                  = DecodeModuleType(SPD[3]),
                SDRAMDensityAndBanks        = StringUtilities.FormatHex(SPD[4]),
                SDRAMAddressing             = StringUtilities.FormatHex(SPD[5]),
                Voltages                    = voltages,
                ModuleOrganization          = StringUtilities.FormatHex(SPD[7]),
                ModuleMemoryBusWidth        = StringUtilities.FormatHex(SPD[8]),
                CapacityGB                  = DecodeCapacityGB(SPD),
                HasThermalSensor            = (SPD[32] & 0x80) != 0,
                ModuleManufacturerID        = moduleManufacturerID,
                ModuleManufacturer          = string.IsNullOrWhiteSpace(moduleManufacturer) ? moduleManufacturerID : moduleManufacturer,
                ModuleManufacturingLocation = StringUtilities.FormatHex(SPD[119]),
                ModuleManufacturingDate     = SPDDecoderUtilities.DecodeManufacturingDate(SPD, 120),
                ModuleSerialNumber          = SPDDecoderUtilities.DecodeSerialNumber(SPD, 122, 4),
                ModulePartNumber            = StringUtilities.DecodeASCII(SPD, 128, 18),
                ModuleRevisionCode          = StringUtilities.FormatHex(SPD[146]),
                DRAMManufacturerID          = DRAMManufacturerID,
                DRAMManufacturer            = string.IsNullOrWhiteSpace(DRAMManufacturer) ? DRAMManufacturerID : DRAMManufacturer,
                SDRAMTimings                = DecodeTimings(SPD),
                SPDFields                   = fields,
                ExtensionProfiles           = MemoryExtensionProfileDecoder.Decode(SPD),
            };

            var storedCRC = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 126);
            var calculatedCRC = SPDDecoderUtilities.CalculateCRC16(SPD, 0, (SPD[0] & 0x80) != 0 ? 117 : 126);

            data.BaseCRC = "stored=" + StringUtilities.FormatHex(storedCRC)
                + ", calculated=" + StringUtilities.FormatHex(calculatedCRC);
            data.BaseCRCValid = storedCRC == calculatedCRC;

            return data;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Decodes the DDR3 module capacity from the SPD density, widths and rank count.
        /// </summary>
        /// <param name="SPD">The module SPD bytes.</param>
        /// <returns>The module capacity in gibibytes, or <see langword="null"/> for unsupported encodings.</returns>
        internal static double? DecodeCapacityGB(byte[] SPD)
        {
            // JEDEC encodes density and bus widths as powers of two. Combining die capacity, devices per rank and rank
            // count yields the module capacity rather than the capacity of a single SDRAM device.
            int densityCode         = SPD[4] & 0x0F;
            int deviceWidthCode     = SPD[7] & 0x07;
            int rankCode            = (SPD[7] >> 3) & 0x07;
            int primaryBusWidthCode = SPD[8] & 0x07;

            if (densityCode > 0x06
             || deviceWidthCode > 0x03
             || primaryBusWidthCode > 0x03)
            {
                return null;
            }

            int sdramCapacityMibit = 256 << densityCode;
            int sdramDeviceWidth   = 4 << deviceWidthCode;
            int primaryBusWidth    = 8 << primaryBusWidthCode;
            int ranks              = rankCode + 1;

            double moduleCapacityMiB =
                (sdramCapacityMibit / 8.0) *
                (primaryBusWidth / (double)sdramDeviceWidth) *
                ranks;

            return decimal.ToDouble(DataUnitConverter.ToGibiByte((decimal)moduleCapacityMiB, DataUnit.MebiByte));
        }

        /// <summary>
        /// Processes decode timings for the DDR3 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The value produced by decode timings.</returns>
        internal static MemoryTimingData DecodeTimings(byte[] SPD)
        {
            // Validate every offset and encoded length before translating the external binary representation.
            var timings = new MemoryTimingData();

            byte fineTimeBase           = SPD[9];
            var  fineTimeBaseDividend   = (byte)(fineTimeBase >> 4);
            var  fineTimeBaseDivisor    = (byte)(fineTimeBase & 0x0F);
            byte mediumTimeBaseDividend = SPD[10];
            byte mediumTimeBaseDivisor  = SPD[11];

            if (fineTimeBaseDivisor == 0 || mediumTimeBaseDivisor == 0)
            {
                return timings;
            }

            decimal fineTimeBaseNanoseconds =
                fineTimeBaseDividend / (decimal)fineTimeBaseDivisor / 1000M;
            decimal mediumTimeBaseNanoseconds =
                mediumTimeBaseDividend / (decimal)mediumTimeBaseDivisor;

            timings.FineTimeBaseNanoseconds                          = fineTimeBaseNanoseconds;
            timings.MediumTimeBaseNanoseconds                        = mediumTimeBaseNanoseconds;
            timings.MinimumCycleTimeNanoseconds                      = CalculateTiming(SPD[12], SPD[34], mediumTimeBaseNanoseconds, fineTimeBaseNanoseconds);
            timings.CASLatenciesSupported                            = DecodeCASLatencies(SPD);
            timings.MinimumCASLatencyTimeNanoseconds                 = CalculateTiming(SPD[16], SPD[35], mediumTimeBaseNanoseconds, fineTimeBaseNanoseconds);
            timings.MinimumWriteRecoveryTimeNanoseconds              = SPD[17] * mediumTimeBaseNanoseconds;
            timings.MinimumRASToCASDelayTimeNanoseconds              = CalculateTiming(SPD[18], SPD[36], mediumTimeBaseNanoseconds, fineTimeBaseNanoseconds);
            timings.MinimumActivateToActivateDelayTimeNanoseconds    = SPD[19] * mediumTimeBaseNanoseconds;
            timings.MinimumRowPrechargeDelayTimeNanoseconds          = CalculateTiming(SPD[20], SPD[37], mediumTimeBaseNanoseconds, fineTimeBaseNanoseconds);
            timings.MinimumActiveToPrechargeDelayTimeNanoseconds     = (((SPD[21] & 0x0F) << 8) | SPD[22]) * mediumTimeBaseNanoseconds;
            timings.MinimumActiveToActiveRefreshDelayTimeNanoseconds = (((SPD[21] & 0xF0) << 4) | SPD[23]) * mediumTimeBaseNanoseconds + unchecked((sbyte)SPD[38]) * fineTimeBaseNanoseconds;
            timings.MinimumRefreshRecoveryDelayTimeNanoseconds       = ((SPD[25] << 8) | SPD[24]) * mediumTimeBaseNanoseconds;
            timings.MinimumWriteToReadTimeNanoseconds                = SPD[26] * mediumTimeBaseNanoseconds;
            timings.MinimumReadToPrechargeTimeNanoseconds            = SPD[27] * mediumTimeBaseNanoseconds;
            timings.MinimumFourActivateWindowTimeNanoseconds         = (((SPD[28] & 0x0F) << 8) | SPD[29]) * mediumTimeBaseNanoseconds;

            return timings;
        }

        /// <summary>
        /// Calculates timing.
        /// </summary>
        /// <param name="mediumTimeBaseValue">The medium time base value used by the operation.</param>
        /// <param name="fineTimeBaseValue">The fine time base value used by the operation.</param>
        /// <param name="mediumTimeBaseNanoseconds">The medium time base nanoseconds used by the operation.</param>
        /// <param name="fineTimeBaseNanoseconds">The fine time base nanoseconds used by the operation.</param>
        /// <returns>The calculated timing value.</returns>
        internal static decimal CalculateTiming(
            byte mediumTimeBaseValue,
            byte fineTimeBaseValue,
            decimal mediumTimeBaseNanoseconds,
            decimal fineTimeBaseNanoseconds)
        {
            return mediumTimeBaseValue * mediumTimeBaseNanoseconds +
                unchecked((sbyte)fineTimeBaseValue) * fineTimeBaseNanoseconds;
        }

        /// <summary>
        /// Processes decode CAS latencies for the DDR3 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The decode CAS latencies entries.</returns>
        internal static IReadOnlyList<int> DecodeCASLatencies(byte[] SPD)
        {
            var casLatencies = (ushort)((SPD[15] << 8) | SPD[14]);
            var values       = new List<int>();

            // Bit zero represents CL4, so the bit position needs the JEDEC base offset before publication.
            for (int i = 0; i < 15; ++i)
            {
                if ((casLatencies & (1 << i)) != 0)
                {
                    values.Add(4 + i);
                }
            }

            return values;
        }

        /// <summary>
        /// Processes decode module type for the DDR3 SPD decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode module type.</param>
        /// <returns>The value produced by decode module type.</returns>
        internal static string DecodeModuleType(byte value)
        {
            // Only the low nibble identifies the mechanical module type; upper bits carry unrelated package data.
            switch (value & 0x0F)
            {
                case 0x01:
                    return "RDIMM";
                case 0x02:
                    return "UDIMM";
                case 0x03:
                    return "SO-DIMM";
                case 0x04:
                    return "Micro-DIMM";
                case 0x05:
                    return "Mini-RDIMM";
                case 0x06:
                    return "Mini-UDIMM";
                case 0x08:
                    return "72b-SO-RDIMM";
                case 0x09:
                    return "72b-SO-UDIMM";
                case 0x0B:
                    return "LRDIMM";
                default:
                    return StringUtilities.FormatHex(value);
            }
        }

        #endregion
    }
}
