// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.BitOperations;
using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Localization;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Provides the DDR5 SPD decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class DDR5SPDDecoder
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of minimum SPD length.
        /// </summary>
        public const int MinimumSPDLength = 1024;

        /// <summary>
        /// Defines the expected size of maximum SPD length.
        /// </summary>
        public const int MaximumSPDLength = 2048;

        /// <summary>
        /// Defines the expected size of SPD length.
        /// </summary>
        public const int SPDLength        = MinimumSPDLength;

        /// <summary>
        /// Specifies the first PMIC descriptor offset in the SPD module information.
        /// </summary>
        private const int PMICDescriptorOffset = 0xC6;

        /// <summary>
        /// Specifies the number of bytes in each PMIC descriptor.
        /// </summary>
        private const int PMICDescriptorLength = 4;

        /// <summary>
        /// Specifies the number of PMIC positions described in DDR5 SPD.
        /// </summary>
        private const int PMICPositionCount = 3;

        /// <summary>
        /// Identifies the installation bit in the SPD PMIC device type byte.
        /// </summary>
        private const byte PMICInstalledMask = 0x80;

        /// <summary>
        /// Selects the PMIC type code in the SPD PMIC device type byte.
        /// </summary>
        private const byte PMICTypeMask = 0x0F;

        /// <summary>
        /// Stores the known fields entries used by this component.
        /// </summary>
        private static readonly SPDFieldDefinition[] s_fields =
        {
            new SPDFieldDefinition(  0,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.NumberOfBytesInSPDDeviceAndBetaLevel                       ),
            new SPDFieldDefinition(  1,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SPDRevisionForBaseConfigurationParameters                  , value => SPDDecoderUtilities.DecodeRevision(value[0])           ),
            new SPDFieldDefinition(  2,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.KeyByteHostBusCommandProtocolType                          , value => SPDDecoderUtilities.DecodeSPDMemoryType(value[0])      ),
            new SPDFieldDefinition(  3,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.KeyByteModuleType                                          , value => DecodeModuleType(value[0])                             ),
            new SPDFieldDefinition(  4,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.FirstSDRAMDensityAndPackage                                ),
            new SPDFieldDefinition(  5,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.FirstSDRAMAddressing                                       ),
            new SPDFieldDefinition(  6,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.FirstSDRAMIOWidth                                          ),
            new SPDFieldDefinition(  7,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.FirstSDRAMBankGroupsAndBanksPerBankGroup                   ),
            new SPDFieldDefinition(  8,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SecondSDRAMDensityAndPackage                               ),
            new SPDFieldDefinition(  9,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SecondSDRAMAddressing                                      ),
            new SPDFieldDefinition( 10,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SecondSDRAMIOWidth                                         ),
            new SPDFieldDefinition( 11,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SecondSDRAMBankGroupsAndBanksPerBankGroup                  ),
            new SPDFieldDefinition( 12,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMBL32AndPostPackageRepair                              ),
            new SPDFieldDefinition( 13,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMDutyCycleAdjusterAndPartialArraySelfRefresh           ),
            new SPDFieldDefinition( 14,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMActivationCountingFaultHandlingAndTemperatureSense    ),
            new SPDFieldDefinition( 16,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMNominalVoltageVDD                                     ),
            new SPDFieldDefinition( 17,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMNominalVoltageVDDQ                                    ),
            new SPDFieldDefinition( 18,   1, MemoryTextKey.CategoryBase   , MemoryTextKey.SDRAMNominalVoltageVPP                                     ),
            new SPDFieldDefinition( 19,   1, HardwareTextKey.Timings      , MemoryTextKey.SDRAMTiming                                                ),
            new SPDFieldDefinition( 20,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumCycleTime                                         ),
            new SPDFieldDefinition( 22,   2, HardwareTextKey.Timings      , HardwareTextKey.MaximumCycleTime                                         ),
            new SPDFieldDefinition( 24,   5, HardwareTextKey.Timings      , HardwareTextKey.CASLatenciesSupported                                    ),
            new SPDFieldDefinition( 30,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumCASLatencyTime                                    ),
            new SPDFieldDefinition( 32,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumRASToCASDelayTime                                 ),
            new SPDFieldDefinition( 34,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumRowPrechargeDelayTime                             ),
            new SPDFieldDefinition( 36,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumActiveToPrechargeDelayTime                        ),
            new SPDFieldDefinition( 38,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumActiveToActiveRefreshDelayTime                    ),
            new SPDFieldDefinition( 40,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumWriteRecoveryTime                                 ),
            new SPDFieldDefinition( 42,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumRefreshRecoveryDelayTime1                         ),
            new SPDFieldDefinition( 44,   2, HardwareTextKey.Timings      , HardwareTextKey.MinimumRefreshRecoveryDelayTime2                         ),
            new SPDFieldDefinition( 46,   2, HardwareTextKey.Timings      , HardwareTextKey.SameBankRefreshRecoveryTime                              ),
            new SPDFieldDefinition( 48,   2, HardwareTextKey.Timings      , HardwareTextKey.NormalRefreshRecoveryTime3DSDifferentLogicalRank         ),
            new SPDFieldDefinition( 50,   2, HardwareTextKey.Timings      , HardwareTextKey.FineGranularityRefreshRecoveryTime3DSDifferentLogicalRank),
            new SPDFieldDefinition( 52,   2, HardwareTextKey.Timings      , HardwareTextKey.SameBankRefreshRecoveryTime3DSDifferentLogicalRank       ),
            new SPDFieldDefinition( 54,   5, HardwareTextKey.Timings      , MemoryTextKey.RefreshManagementAndAdaptiveRefreshManagement              ),
            new SPDFieldDefinition( 60,  26, HardwareTextKey.Timings      , MemoryTextKey.SecondaryTimingParameters                                  ),
            new SPDFieldDefinition(192,   1, HardwareTextKey.Module       , MemoryTextKey.SPDRevisionForStandardModuleParameters                     , value => SPDDecoderUtilities.DecodeRevision(value[0])           ),
            new SPDFieldDefinition(193,  47, HardwareTextKey.Module       , MemoryTextKey.CommonModuleParameters                                     ),
            new SPDFieldDefinition(240, 208, HardwareTextKey.Module       , MemoryTextKey.StandardModuleParameters                                   ),
            new SPDFieldDefinition(510,   2, MemoryTextKey.CategoryBase   , MemoryTextKey.CRCForSPDBytes0To509                                       ),
            new SPDFieldDefinition(512,   2, HardwareTextKey.Manufacturing, MemoryTextKey.ModuleManufacturerID                                       , value => SPDDecoderUtilities.DecodeManufacturerID(value, 0)     ),
            new SPDFieldDefinition(514,   1, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleManufacturingLocation                              ),
            new SPDFieldDefinition(515,   2, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleManufacturingDate                                  , value => SPDDecoderUtilities.DecodeManufacturingDate(value, 0)  ),
            new SPDFieldDefinition(517,   4, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleSerialNumber                                       , value => SPDDecoderUtilities.DecodeSerialNumber(value, 0, 4)    ),
            new SPDFieldDefinition(521,  30, HardwareTextKey.Manufacturing, HardwareTextKey.ModulePartNumber                                         , value => StringUtilities.DecodeASCII(value, 0, value.Length)),
            new SPDFieldDefinition(551,   1, HardwareTextKey.Manufacturing, HardwareTextKey.ModuleRevisionCode                                       ),
            new SPDFieldDefinition(552,   2, HardwareTextKey.Manufacturing, MemoryTextKey.DRAMManufacturerID                                         , value => SPDDecoderUtilities.DecodeManufacturerID(value, 0)     ),
            new SPDFieldDefinition(554,   1, HardwareTextKey.Manufacturing, HardwareTextKey.DRAMStepping                                             ),
        };

        #endregion

        #region Public

        /// <summary>
        /// Processes decode for the DDR5 SPD decoder component.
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
                throw new ArgumentException("A DDR5 SPD dump must contain at least 1024 bytes.", nameof(SPD));
            }

            var declaredSPDLength = DecodeSPDLength(SPD);

            if (SPD.Length < declaredSPDLength)
            {
                throw new ArgumentException("The DDR5 SPD dump is shorter than the length encoded in byte 0.", nameof(SPD));
            }

            var moduleManufacturerID = SPDDecoderUtilities.DecodeManufacturerID  (SPD, 512);
            var moduleManufacturer   = SPDDecoderUtilities.DecodeManufacturerName(SPD, 512);
            var DRAMManufacturerID   = SPDDecoderUtilities.DecodeManufacturerID  (SPD, 552);
            var DRAMManufacturer     = SPDDecoderUtilities.DecodeManufacturerName(SPD, 552);

            var voltages = MemoryVoltageDecoder.DecodeDDR5ModuleVoltages(SPD);

            var data = new MemoryStaticData
            {
                MemoryType                  = MemoryType.DDR5,
                SPDLength                   = declaredSPDLength,
                SPDMemoryTypeCode           = SPD[2],
                SPDRevision                 = SPDDecoderUtilities.DecodeRevision(SPD[1]),
                ModuleType                  = DecodeModuleType(SPD[3]),
                SDRAMDensityAndBanks        = StringUtilities.FormatHex(SPD[4]),
                SDRAMAddressing             = StringUtilities.FormatHex(SPD[5]),
                Voltages                    = voltages,
                ModuleOrganization          = ByteArrayExtensions.HasRange(SPD, 234, 1) ? StringUtilities.FormatHex(SPD[234]) : string.Empty,
                ModuleMemoryBusWidth        = ByteArrayExtensions.HasRange(SPD, 235, 1) ? StringUtilities.FormatHex(SPD[235]) : string.Empty,
                CapacityGB                  = DecodeCapacityGB(SPD),
                HasThermalSensor            = false,
                ModuleManufacturerID        = moduleManufacturerID,
                ModuleManufacturer          = string.IsNullOrWhiteSpace(moduleManufacturer) ? moduleManufacturerID : moduleManufacturer,
                ModuleManufacturingLocation = StringUtilities.FormatHex(SPD[514]),
                ModuleManufacturingDate     = SPDDecoderUtilities.DecodeManufacturingDate(SPD, 515),
                ModuleSerialNumber          = SPDDecoderUtilities.DecodeSerialNumber(SPD, 517, 4),
                ModulePartNumber            = StringUtilities.DecodeASCII(SPD, 521, 30),
                ModuleRevisionCode          = StringUtilities.FormatHex(SPD[551]),
                DRAMManufacturerID          = DRAMManufacturerID,
                DRAMManufacturer            = string.IsNullOrWhiteSpace(DRAMManufacturer) ? DRAMManufacturerID : DRAMManufacturer,
                DRAMStepping                = StringUtilities.FormatHex(SPD[554]),
                SDRAMTimings                = DecodeTimings(SPD),
                SPDFields                   = SPDFieldReader.Read(SPD, s_fields),
                ExtensionProfiles           = MemoryExtensionProfileDecoder.Decode(SPD),
            };

            var storedCRC = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 510);

            // DDR5 protects the first 510 bytes and stores the checksum in the final two bytes of the base block.
            var calculatedCRC = SPDDecoderUtilities.CalculateCRC16(SPD, 0, 510);

            data.BaseCRC = "stored=" + StringUtilities.FormatHex(storedCRC)
                + ", calculated=" + StringUtilities.FormatHex(calculatedCRC);

            data.BaseCRCValid = storedCRC == calculatedCRC;

            return data;
        }

        /// <summary>
        /// Processes decode SPD length for the DDR5 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The value produced by decode SPD length.</returns>
        public static int DecodeSPDLength(byte[] SPD)
        {
            if (SPD == null || SPD.Length == 0)
            {
                return MinimumSPDLength;
            }

            // JEDEC encodes the total SPD capacity in bits 6:4 of byte zero.
            switch ((SPD[0] >> 4) & 0x07)
            {
                case 0x01:
                    return 256;
                case 0x02:
                    return 512;
                case 0x03:
                    return MinimumSPDLength;
                case 0x04:
                    return MaximumSPDLength;
                default:
                    // Reserved encodings fall back to the bytes already available without dropping below the base block.
                    return SPD.Length >= MinimumSPDLength
                         ? SPD.Length
                         : MinimumSPDLength;
            }
        }

        /// <summary>
        /// Determines whether base section plausible.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsBaseSectionPlausible(byte[] SPD)
        {
            if (!ByteArrayExtensions.HasRange(SPD, 0, 512))
            {
                return false;
            }

            if (SPD[2] != 0x12 && SPD[2] != 0x13)
            {
                return false;
            }

            var storedCRC = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 510);

            if (storedCRC == 0)
            {
                return false;
            }

            var calculatedCRC = SPDDecoderUtilities.CalculateCRC16(SPD, 0, 510);

            return storedCRC == calculatedCRC;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads an installed PMIC descriptor from DDR5 SPD.
        /// </summary>
        /// <param name="SPD">The SPD image.</param>
        /// <param name="index">The zero-based PMIC position.</param>
        /// <param name="type">The declared PMIC type.</param>
        /// <param name="vendorID0">The JEP106 continuation byte recorded in SPD.</param>
        /// <param name="vendorID1">The JEP106 manufacturer code recorded in SPD.</param>
        /// <returns><see langword="true"/> when the position declares a supported PMIC with a valid manufacturer ID.</returns>
        internal static bool TryReadPMICDescriptor(
            byte[] SPD,
            int index,
            out DDR5PMICType type,
            out byte vendorID0,
            out byte vendorID1)
        {
            type = default;

            vendorID0 = 0;
            vendorID1 = 0;

            if (index is < 0 or >= PMICPositionCount)
            {
                return false;
            }

            var offset = PMICDescriptorOffset + index * PMICDescriptorLength;

            if (!ByteArrayExtensions.HasRange(SPD, offset, PMICDescriptorLength))
            {
                return false;
            }

            // One installation bit per position. Type zero is a valid PMIC5000 code.
            byte deviceType = SPD[offset + 2];
            var declaredType = (DDR5PMICType)(deviceType & PMICTypeMask);

            if ((deviceType & PMICInstalledMask) == 0
             || declaredType > DDR5PMICType.PMIC5030
             || !SPDDecoderUtilities.IsValidJEP106ManufacturerID(SPD[offset], SPD[offset + 1]))
            {
                return false;
            }

            type = declaredType;

            vendorID0 = SPD[offset];
            vendorID1 = SPD[offset + 1];

            return true;
        }

        /// <summary>
        /// Processes decode capacity GB for the DDR5 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The value produced by decode capacity GB.</returns>
        internal static double? DecodeCapacityGB(byte[] SPD)
        {
            int firstDensityAndPackage  = SPD[  4];
            int secondDensityAndPackage = SPD[  8];
            int dimmAttributes          = SPD[233];
            int organization            = SPD[234];

            var firstDensityPerDie  = BitHandler.GetBits(firstDensityAndPackage , 0, 4);
            var firstDiePerPackage  = BitHandler.GetBits(firstDensityAndPackage , 5, 7);
            var secondDensityPerDie = BitHandler.GetBits(secondDensityAndPackage, 0, 4);
            var secondDiePerPackage = BitHandler.GetBits(secondDensityAndPackage, 5, 7);
            var rowsOfDRAMs         = BitHandler.GetBits(dimmAttributes         , 1, 3);
            var rankMix             = BitHandler.GetBits(organization           , 6, 6);
            var packageRanks        = BitHandler.GetBits(organization           , 3, 5);

            // Symmetric ranks use the primary package density for every populated row and rank.
            if (rankMix == 0)
            {
                return GetDies(firstDiePerPackage) *
                    GetDensityPerDieGB(firstDensityPerDie) *
                    GetRows(rowsOfDRAMs) *
                    GetRanks(packageRanks);
            }

            // Asymmetric ranks combine the two package descriptions before applying row and rank multiplicity.
            if (rankMix == 1)
            {
                return
                    (GetDies(firstDiePerPackage) * GetDensityPerDieGB(firstDensityPerDie) +
                     GetDies(secondDiePerPackage) * GetDensityPerDieGB(secondDensityPerDie)) *
                    GetRows(rowsOfDRAMs) *
                    GetRanks(packageRanks);
            }

            return null;
        }

        /// <summary>
        /// Processes decode timings for the DDR5 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The value produced by decode timings.</returns>
        internal static MemoryTimingData DecodeTimings(byte[] SPD)
        {
            const decimal MTB = 1.0M;
            const decimal FTB = 0.001M;

            // DDR5 base timings are expressed in picosecond-scale fine timebase units; keep them as decimals until the
            // complete timing model is assembled to avoid cumulative floating-point rounding.
            var timings = new MemoryTimingData
            {
                MediumTimeBaseNanoseconds                                            = MTB,
                FineTimeBaseNanoseconds                                              = FTB,
                MinimumCycleTimeNanoseconds                                          = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x14) * FTB,
                MaximumCycleTimeNanoseconds                                          = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x16) * FTB,
                CASLatenciesSupported                                                = DecodeCASLatencies(SPD),
                MinimumCASLatencyTimeNanoseconds                                     = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x1E) * FTB,
                MinimumRASToCASDelayTimeNanoseconds                                  = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x20) * FTB,
                MinimumRowPrechargeDelayTimeNanoseconds                              = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x22) * FTB,
                MinimumActiveToPrechargeDelayTimeNanoseconds                         = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x24) * FTB,
                MinimumActiveToActiveRefreshDelayTimeNanoseconds                     = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x26) * FTB,
                MinimumWriteRecoveryTimeNanoseconds                                  = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x28) * FTB,
                MinimumRefreshRecoveryDelayTime1Nanoseconds                          = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x2A),
                MinimumRefreshRecoveryDelayTime2Nanoseconds                          = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x2C),
                SameBankRefreshRecoveryTimeNanoseconds                               = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x2E),
                NormalRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds          = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x30),
                FineGranularityRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x32),
                SameBankRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds        = SPDDecoderUtilities.ReadUInt16LittleEndian(SPD, 0x34),
            };

            return timings;
        }

        /// <summary>
        /// Processes decode CAS latencies for the DDR5 SPD decoder component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <returns>The decode CAS latencies entries.</returns>
        internal static IReadOnlyList<int> DecodeCASLatencies(byte[] SPD)
        {
            ulong casLatencies = 0;

            for (int i = 0; i < 5; ++i)
            {
                casLatencies |= (ulong)SPD[0x18 + i] << (i * 8);
            }

            var values = new List<int>();

            for (int i = 0; i < 40; ++i)
            {
                if ((casLatencies & (1UL << i)) != 0)
                {
                    values.Add(20 + i * 2);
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
            switch (rawValue)
            {
                case 0x0:
                    return 1;
                case 0x1:
                case 0x2:
                    return 2;
                case 0x3:
                    return 4;
                case 0x4:
                    return 8;
                case 0x5:
                    return 16;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Retrieves density per die GB.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The requested density per die GB.</returns>
        internal static double GetDensityPerDieGB(int rawValue)
        {
            // Density codes are a JEDEC lookup table rather than a continuous power-of-two sequence.
            switch (rawValue)
            {
                case 0x01:
                    return 4;
                case 0x02:
                    return 8;
                case 0x03:
                    return 12;
                case 0x04:
                    return 16;
                case 0x05:
                    return 24;
                case 0x06:
                    return 32;
                case 0x07:
                    return 48;
                case 0x08:
                    return 64;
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
        /// Retrieves rows.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The requested rows.</returns>
        internal static int GetRows(int rawValue)
        {
            switch (rawValue)
            {
                case 0x1:
                    return 1;
                case 0x2:
                    return 2;
                case 0x3:
                    return 4;
                case 0x4:
                    return 3;
                default:
                    return 1;
            }
        }

        /// <summary>
        /// Processes decode module type for the DDR5 SPD decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode module type.</param>
        /// <returns>The value produced by decode module type.</returns>
        internal static string DecodeModuleType(byte value)
        {
            // Mask package flags before interpreting the JEDEC module-type code.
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
                    return "CUDIMM";
                case 0x06:
                    return "CSODIMM";
                case 0x07:
                    return "MRDIMM / DDIMM";
                case 0x0B:
                    return "Solder Down";
                default:
                    return StringUtilities.FormatHex(value);
            }
        }

        #endregion
    }
}
