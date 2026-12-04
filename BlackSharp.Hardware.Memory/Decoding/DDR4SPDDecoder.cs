// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.BitOperations;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Localization;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Provides the DDR4 SPD decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class DDR4SPDDecoder
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of SPD length.
        /// </summary>
        public const int SPDLength = 512;

        /// <summary>
        /// Stores the known fields entries used by this component.
        /// </summary>
        private static readonly SPDFieldDefinition[] s_fields =
        {
            new SPDFieldDefinition(  0,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.NumberOfSPDBytesUsedAndSPDDeviceSize              ),
            new SPDFieldDefinition(  1,   1, MemoryTextKey.CategoryBase     , HardwareTextKey.SPDRevision                                     , value => SPDDecoderUtilities.DecodeRevision(value[0])           ),
            new SPDFieldDefinition(  2,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.DRAMDeviceType                                    , value => SPDDecoderUtilities.DecodeSPDMemoryType(value[0])      ),
            new SPDFieldDefinition(  3,   1, MemoryTextKey.CategoryBase     , HardwareTextKey.ModuleType                                      , value => DecodeModuleType(value[0])                             ),
            new SPDFieldDefinition(  4,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.SDRAMDensityAndBanks                              ),
            new SPDFieldDefinition(  5,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.SDRAMAddressing                                   ),
            new SPDFieldDefinition(  6,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.SDRAMPackageType                                  ),
            new SPDFieldDefinition(  7,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.SDRAMOptionalFeatures                             ),
            new SPDFieldDefinition(  8,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.SDRAMThermalAndRefreshOptions                     ),
            new SPDFieldDefinition(  9,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.OtherSDRAMOptionalFeatures                        ),
            new SPDFieldDefinition( 10,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.SecondarySDRAMPackageType                         ),
            new SPDFieldDefinition( 11,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.ModuleNominalVoltage                              ),
            new SPDFieldDefinition( 12,   1, MemoryTextKey.CategoryBase     , HardwareTextKey.ModuleOrganization                              ),
            new SPDFieldDefinition( 13,   1, MemoryTextKey.CategoryBase     , HardwareTextKey.ModuleMemoryBusWidth                            ),
            new SPDFieldDefinition( 14,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.ModuleThermalSensor                               ),
            new SPDFieldDefinition( 15,   1, MemoryTextKey.CategoryBase     , MemoryTextKey.ExtendedModuleType                                ),
            new SPDFieldDefinition( 17,   1, HardwareTextKey.Timings        , MemoryTextKey.Timebases                                         ),
            new SPDFieldDefinition( 18,   1, HardwareTextKey.Timings        , HardwareTextKey.MinimumCycleTime                                ),
            new SPDFieldDefinition( 19,   1, HardwareTextKey.Timings        , HardwareTextKey.MaximumCycleTime                                ),
            new SPDFieldDefinition( 20,   4, HardwareTextKey.Timings        , HardwareTextKey.CASLatenciesSupported                           ),
            new SPDFieldDefinition( 24,   1, HardwareTextKey.Timings        , HardwareTextKey.MinimumCASLatencyTime                           ),
            new SPDFieldDefinition( 25,   1, HardwareTextKey.Timings        , HardwareTextKey.MinimumRASToCASDelayTime                        ),
            new SPDFieldDefinition( 26,   1, HardwareTextKey.Timings        , HardwareTextKey.MinimumRowPrechargeDelayTime                    ),
            new SPDFieldDefinition( 27,   3, HardwareTextKey.Timings        , MemoryTextKey.TRASminAndTRCmin                                  ),
            new SPDFieldDefinition( 30,   2, HardwareTextKey.Timings        , HardwareTextKey.MinimumRefreshRecoveryDelayTime1                ),
            new SPDFieldDefinition( 32,   2, HardwareTextKey.Timings        , HardwareTextKey.MinimumRefreshRecoveryDelayTime2                ),
            new SPDFieldDefinition( 34,   2, HardwareTextKey.Timings        , HardwareTextKey.MinimumRefreshRecoveryDelayTime4                ),
            new SPDFieldDefinition( 36,   2, HardwareTextKey.Timings        , HardwareTextKey.MinimumFourActivateWindowTime                   ),
            new SPDFieldDefinition( 38,   1, HardwareTextKey.Timings        , HardwareTextKey.MinimumActivateToActivateDelayDifferentBankGroup),
            new SPDFieldDefinition( 39,   1, HardwareTextKey.Timings        , HardwareTextKey.MinimumActivateToActivateDelaySameBankGroup     ),
            new SPDFieldDefinition( 40,   1, HardwareTextKey.Timings        , HardwareTextKey.MinimumCASToCASDelaySameBankGroup               ),
            new SPDFieldDefinition( 60,  18, MemoryTextKey.CategoryConnector, MemoryTextKey.ConnectorToSDRAMBitMapping                        ),
            new SPDFieldDefinition(117,   9, HardwareTextKey.Timings        , MemoryTextKey.FineTimingOffsets                                 ),
            new SPDFieldDefinition(126,   2, MemoryTextKey.CategoryBase     , MemoryTextKey.CRCForBaseConfigurationSection                    ),
            new SPDFieldDefinition(128, 128, HardwareTextKey.Module         , MemoryTextKey.BaseModuleTypeSection                             ),
            new SPDFieldDefinition(256,  64, MemoryTextKey.CategoryExtended , MemoryTextKey.ExtendedFunctionParameterBlock                    ),
            new SPDFieldDefinition(320,   2, HardwareTextKey.Manufacturing  , MemoryTextKey.ModuleManufacturerID                              , value => SPDDecoderUtilities.DecodeManufacturerID(value, 0)     ),
            new SPDFieldDefinition(322,   1, HardwareTextKey.Manufacturing  , HardwareTextKey.ModuleManufacturingLocation                     ),
            new SPDFieldDefinition(323,   2, HardwareTextKey.Manufacturing  , HardwareTextKey.ModuleManufacturingDate                         , value => SPDDecoderUtilities.DecodeManufacturingDate(value, 0)  ),
            new SPDFieldDefinition(325,   4, HardwareTextKey.Manufacturing  , HardwareTextKey.ModuleSerialNumber                              , value => SPDDecoderUtilities.DecodeSerialNumber(value, 0, 4)    ),
            new SPDFieldDefinition(329,  20, HardwareTextKey.Manufacturing  , HardwareTextKey.ModulePartNumber                                , value => StringUtilities.DecodeASCII(value, 0, value.Length)),
            new SPDFieldDefinition(349,   1, HardwareTextKey.Manufacturing  , HardwareTextKey.ModuleRevisionCode                              ),
            new SPDFieldDefinition(350,   2, HardwareTextKey.Manufacturing  , MemoryTextKey.DRAMManufacturerID                                , value => SPDDecoderUtilities.DecodeManufacturerID(value, 0)     ),
        };

        #endregion

        #region Public

        /// <summary>
        /// Processes decode for the DDR4 SPD decoder component.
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
                throw new ArgumentException("A complete DDR4 SPD dump must contain 512 bytes.", nameof(SPD));
            }

            // DDR4 places module and DRAM manufacturer continuations in the second SPD page; decode
            // both identities independently before interpreting the remaining module fields.
            var moduleManufacturerID = SPDDecoderUtilities.DecodeManufacturerID  (SPD, 320);
            var moduleManufacturer   = SPDDecoderUtilities.DecodeManufacturerName(SPD, 320);
            var DRAMManufacturerID   = SPDDecoderUtilities.DecodeManufacturerID  (SPD, 350);
            var DRAMManufacturer     = SPDDecoderUtilities.DecodeManufacturerName(SPD, 350);

            var voltages = MemoryVoltageDecoder.DecodeDDR4ModuleVoltages(SPD[11]);

            var data = new MemoryStaticData
            {
                MemoryType                  = MemoryType.DDR4,
                SPDLength                   = SPDLength,
                SPDMemoryTypeCode           = SPD[2],
                SPDRevision                 = SPDDecoderUtilities.DecodeRevision(SPD[1]),
                ModuleType                  = DecodeModuleType(SPD[3]),
                SDRAMDensityAndBanks        = StringUtilities.FormatHex(SPD[4]),
                SDRAMAddressing             = StringUtilities.FormatHex(SPD[5]),
                Voltages                    = voltages,
                ModuleOrganization          = StringUtilities.FormatHex(SPD[12]),
                ModuleMemoryBusWidth        = StringUtilities.FormatHex(SPD[13]),
                CapacityGB                  = DecodeCapacityGB(SPD),
                HasThermalSensor            = (SPD[14] & 0x80) != 0,
                ModuleManufacturerID        = moduleManufacturerID,
                ModuleManufacturer          = string.IsNullOrWhiteSpace(moduleManufacturer) ? moduleManufacturerID : moduleManufacturer,
                ModuleManufacturingLocation = StringUtilities.FormatHex(SPD[322]),
                ModuleManufacturingDate     = SPDDecoderUtilities.DecodeManufacturingDate(SPD, 323),
                ModuleSerialNumber          = SPDDecoderUtilities.DecodeSerialNumber(SPD, 325, 4),
                ModulePartNumber            = StringUtilities.DecodeASCII(SPD, 329, 20),
                ModuleRevisionCode          = StringUtilities.FormatHex(SPD[349]),
                DRAMManufacturerID          = DRAMManufacturerID,
                DRAMManufacturer            = string.IsNullOrWhiteSpace(DRAMManufacturer) ? DRAMManufacturerID : DRAMManufacturer,
                SDRAMTimings                = DecodeTimings(SPD),
                SPDFields                   = SPDFieldReader.Read(SPD, s_fields),
                ExtensionProfiles           = MemoryExtensionProfileDecoder.Decode(SPD),
            };

            var storedCRC     = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 126);
            var calculatedCRC = SPDDecoderUtilities.CalculateCRC16(SPD, 0, 126);

            data.BaseCRC = "stored=" + StringUtilities.FormatHex(storedCRC)
                + ", calculated=" + StringUtilities.FormatHex(calculatedCRC);
            data.BaseCRCValid = storedCRC == calculatedCRC;

            return data;
        }

        #endregion

        #region Internal

        /// <summary>
        /// The supported DDR4 density codes in ascending die capacity.
        /// </summary>
        private static readonly int[] s_densityCodesBySize = { 0, 1, 2, 3, 4, 5, 8, 6, 9, 7 };

        /// <summary>
        /// Calculates the usable DDR4 module capacity.
        /// </summary>
        /// <param name="SPD">A non-null DDR4 SPD buffer containing at least 14 bytes.</param>
        /// <returns>Capacity in GiB or <see langword="null"/> for unsupported density, bus width, device width, or rank layouts.</returns>
        internal static double? DecodeCapacityGB(byte[] SPD)
        {
            var densityCode      = BitHandler.GetBits(SPD[ 4]     , 0, 3);
            int primaryPackage   = SPD[ 6];
            int secondaryPackage = SPD[10];
            int organization     = SPD[12];
            var deviceWidthCode  = BitHandler.GetBits(organization, 0, 2);
            var busWidthCode     = BitHandler.GetBits(SPD[13]     , 0, 2);
            var primaryDensity   = GetCapacityPerDieGB(densityCode);

            if (primaryDensity == 0 || busWidthCode > 3 || deviceWidthCode > 3)
            {
                return null;
            }

            // Use the primary data bus width.
            var busWidth    = 8 << busWidthCode;
            var deviceWidth = 4 << deviceWidthCode;

            if (deviceWidth > busWidth)
            {
                return null;
            }

            var devicesPerRank = busWidth / deviceWidth;
            var packageRanks   = GetRanks(BitHandler.GetBits(organization, 3, 5));
            var primaryDies    = GetDies(BitHandler.GetBits(primaryPackage, 4, 6));
            var primaryIs3DS   = (primaryPackage & 0x03) == 0x02;

            if ((organization & 0x40) == 0)
            {
                // Only single-load 3DS stacks have multiple logical ranks per package rank.
                var logicalRanks = packageRanks * (primaryIs3DS ? primaryDies : 1);

                return primaryDensity / 8 * devicesPerRank * logicalRanks;
            }

            var secondaryDies  = GetDies(BitHandler.GetBits(secondaryPackage, 4, 6));
            var secondaryIs3DS = (secondaryPackage & 0x03) == 0x02;
            var densityStep    = BitHandler.GetBits(secondaryPackage, 2, 3);
            var densityIndex   = Array.IndexOf(s_densityCodesBySize, densityCode) - densityStep;

            // Count one package rank per package type for 3DS.
            // For the supported non-3DS layouts, count one package rank per die.
            if (densityStep == 3 || densityIndex < 0 || primaryIs3DS != secondaryIs3DS
             || packageRanks != (primaryIs3DS ? 2 : primaryDies + secondaryDies))
            {
                return null;
            }

            var secondaryDensity = GetCapacityPerDieGB(s_densityCodesBySize[densityIndex]);

            return (primaryDensity * primaryDies + secondaryDensity * secondaryDies) / 8 * devicesPerRank;
        }

        /// <summary>
        /// Processes decode timings for the DDR4 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The value produced by decode timings.</returns>
        internal static MemoryTimingData DecodeTimings(byte[] SPD)
        {
            // DDR4 combines a medium time base with signed fine corrections stored in the high SPD area. Calculating all
            // values in decimal nanoseconds avoids accumulating floating-point error across the packed fields.
            const decimal MTB = 0.125M;
            const decimal FTB = 0.001M;

            // Several delays split their high bits across shared bytes. Reassemble those fields before applying the
            // medium time base, then add a fine correction only where JEDEC defines one.
            var timings = new MemoryTimingData
            {
                MediumTimeBaseNanoseconds                                   = MTB,
                FineTimeBaseNanoseconds                                     = FTB,
                MinimumCycleTimeNanoseconds                                 = SPD[18] * MTB + unchecked((sbyte)SPD[125]) * FTB,
                MaximumCycleTimeNanoseconds                                 = SPD[19] * MTB + unchecked((sbyte)SPD[124]) * FTB,
                CASLatenciesSupported                                       = DecodeCASLatencies(SPD),
                MinimumCASLatencyTimeNanoseconds                            = SPD[24] * MTB + unchecked((sbyte)SPD[123]) * FTB,
                MinimumRASToCASDelayTimeNanoseconds                         = SPD[25] * MTB + unchecked((sbyte)SPD[122]) * FTB,
                MinimumRowPrechargeDelayTimeNanoseconds                     = SPD[26] * MTB + unchecked((sbyte)SPD[121]) * FTB,
                MinimumActiveToPrechargeDelayTimeNanoseconds                = (((SPD[27] & 0x0F) << 8) | SPD[28]) * MTB,
                MinimumActiveToActiveRefreshDelayTimeNanoseconds            = (((SPD[27] & 0xF0) << 4) | SPD[29]) * MTB + unchecked((sbyte)SPD[120]) * FTB,
                MinimumRefreshRecoveryDelayTime1Nanoseconds                 = ((SPD[31] << 8) | SPD[30]) * MTB,
                MinimumRefreshRecoveryDelayTime2Nanoseconds                 = ((SPD[33] << 8) | SPD[32]) * MTB,
                MinimumRefreshRecoveryDelayTime4Nanoseconds                 = ((SPD[35] << 8) | SPD[34]) * MTB,
                MinimumFourActivateWindowTimeNanoseconds                    = (((SPD[36] & 0x0F) << 8) | SPD[37]) * MTB,
                MinimumActivateToActivateDelayDifferentBankGroupNanoseconds = SPD[38] * MTB + unchecked((sbyte)SPD[119]) * FTB,
                MinimumActivateToActivateDelaySameBankGroupNanoseconds      = SPD[39] * MTB + unchecked((sbyte)SPD[118]) * FTB,
                MinimumCASToCASDelaySameBankGroupNanoseconds                = SPD[40] * MTB + unchecked((sbyte)SPD[117]) * FTB,
                MinimumWriteRecoveryTimeNanoseconds                         = (((SPD[41] & 0x0F) << 8) | SPD[42]) * MTB,
                MinimumWriteToReadTimeDifferentBankGroupNanoseconds         = (((SPD[43] & 0x0F) << 8) | SPD[44]) * MTB,
                MinimumWriteToReadTimeSameBankGroupNanoseconds              = (((SPD[43] & 0xF0) << 4) | SPD[45]) * MTB,
            };

            return timings;
        }

        /// <summary>
        /// Processes decode CAS latencies for the DDR4 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The decode CAS latencies entries.</returns>
        internal static IReadOnlyList<int> DecodeCASLatencies(byte[] SPD)
        {
            // Expand the SPD latency bitset into concrete cycle counts using the DDR4-defined base offset.
            uint casLatencies = 0;

            // Assemble the four SPD latency bytes while masking the reserved bits in the final byte.
            for (int i = 0; i < 4; ++i)
            {
                byte casByte = SPD[20 + i];

                if (i < 3)
                {
                    casLatencies |= (uint)(casByte << (i * 8));
                }
                else
                {
                    casLatencies |= (uint)((casByte & 0x3F) << (i * 8));
                }
            }

            int lowestCASLatency = (SPD[23] & 0x80) == 0 ? 7 : 23;
            var values           = new List<int>();

            for (int i = 0; i < 30; ++i)
            {
                if ((casLatencies & (1u << i)) != 0)
                {
                    values.Add(lowestCASLatency + i);
                }
            }

            return values;
        }

        /// <summary>
        /// Retrieves dies.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The requested dies.</returns>
        internal static int GetDies(int rawValue)
        {
            return rawValue + 1;
        }

        /// <summary>
        /// Decodes the DDR4 SPD density per die.
        /// </summary>
        /// <param name="rawValue">The SPD density code.</param>
        /// <returns>The density in gibibits, or zero for an unknown code.</returns>
        internal static double GetCapacityPerDieGB(int rawValue)
        {
            // Density codes form a JEDEC lookup table and are not monotonic after 0x07, so they cannot be calculated with
            // a simple power-of-two expression.
            switch (rawValue)
            {
                case 0x0:
                    return 0.25;
                case 0x1:
                    return 0.5;
                case 0x2:
                    return 1;
                case 0x3:
                    return 2;
                case 0x4:
                    return 4;
                case 0x5:
                    return 8;
                case 0x6:
                    return 16;
                case 0x7:
                    return 32;
                case 0x8:
                    return 12;
                case 0x9:
                    return 24;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Retrieves ranks.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The requested ranks.</returns>
        internal static int GetRanks(int rawValue)
        {
            return rawValue + 1;
        }

        /// <summary>
        /// Processes decode module type for the DDR4 SPD decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode module type.</param>
        /// <returns>The value produced by decode module type.</returns>
        internal static string DecodeModuleType(byte value)
        {
            // Module type occupies the low nibble; the upper bits describe hybrid and extension details handled
            // elsewhere in the decoder.
            switch (value & 0x0F)
            {
                case 0x01:
                    return "RDIMM";
                case 0x02:
                    return "UDIMM";
                case 0x03:
                    return "SO-DIMM";
                case 0x04:
                    return "LRDIMM";
                case 0x05:
                    return "Mini-RDIMM";
                case 0x06:
                    return "Mini-UDIMM";
                case 0x08:
                    return "72b-SO-RDIMM";
                case 0x09:
                    return "72b-SO-UDIMM";
                case 0x0C:
                    return "16b-SO-DIMM";
                case 0x0D:
                    return "32b-SO-DIMM";
                default:
                    return StringUtilities.FormatHex(value);
            }
        }

        #endregion
    }
}
