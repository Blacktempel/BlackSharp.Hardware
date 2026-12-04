// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Provides the SMART text keys implementation used by the hardware monitoring system.
    /// </summary>
    public static class SmartTextKeys
    {
        #region Fields

        /// <summary>
        /// Defines the stable prefix used when creating attribute prefix identifiers.
        /// </summary>
        public const string AttributePrefix = "Smart.Attribute.";

        /// <summary>
        /// Defines the fixed adaptive read retry attempts value used by this component.
        /// </summary>
        public const string AdaptiveReadRetryAttempts = "AdaptiveReadRetryAttempts";

        /// <summary>
        /// Defines the fixed airflow temperature value used by this component.
        /// </summary>
        public const string AirflowTemperature = "AirflowTemperature";

        /// <summary>
        /// Defines the fixed available reserved space value used by this component.
        /// </summary>
        public const string AvailableReservedSpace = "AvailableReservedSpace";

        /// <summary>
        /// Defines the fixed available spare value used by this component.
        /// </summary>
        public const string AvailableSpare = "AvailableSpare";

        /// <summary>
        /// Defines the fixed available spare threshold value used by this component.
        /// </summary>
        public const string AvailableSpareThreshold = "AvailableSpareThreshold";

        /// <summary>
        /// Defines the expected size of average erase count.
        /// </summary>
        public const string AverageEraseCount = "AverageEraseCount";

        /// <summary>
        /// Defines the expected size of average erase count max erase count.
        /// </summary>
        public const string AverageEraseCountMaxEraseCount = "AverageEraseCountMaxEraseCount";

        /// <summary>
        /// Defines the expected size of average NAND erase count.
        /// </summary>
        public const string AverageNANDEraseCount = "AverageNANDEraseCount";

        /// <summary>
        /// Defines the fixed average PE cycles value used by this component.
        /// </summary>
        public const string AveragePECycles = "AveragePECycles";

        /// <summary>
        /// Defines the expected size of background program page count.
        /// </summary>
        public const string BackgroundProgramPageCount = "BackgroundProgramPageCount";

        /// <summary>
        /// Defines the expected size of bad block count.
        /// </summary>
        public const string BadBlockCount = "BadBlockCount";

        /// <summary>
        /// Defines the fixed bad block full flag value used by this component.
        /// </summary>
        public const string BadBlockFullFlag = "BadBlockFullFlag";

        /// <summary>
        /// Defines the expected size of bad cluster table count.
        /// </summary>
        public const string BadClusterTableCount = "BadClusterTableCount";

        /// <summary>
        /// Defines the expected size of bit error count.
        /// </summary>
        public const string BitErrorCount = "BitErrorCount";

        /// <summary>
        /// Defines the expected size of CRC error count.
        /// </summary>
        public const string CRCErrorCount = "CRCErrorCount";

        /// <summary>
        /// Defines the fixed capacitor health value used by this component.
        /// </summary>
        public const string CapacitorHealth = "CapacitorHealth";

        /// <summary>
        /// Defines the expected size of clean shutdown count.
        /// </summary>
        public const string CleanShutdownCount = "CleanShutdownCount";

        /// <summary>
        /// Defines the maximum duration allowed for command timeout.
        /// </summary>
        public const string CommandTimeout = "CommandTimeout";

        /// <summary>
        /// Defines the fixed composite temperature value used by this component.
        /// </summary>
        public const string CompositeTemperature = "CompositeTemperature";

        /// <summary>
        /// Defines the fixed controller busy time value used by this component.
        /// </summary>
        public const string ControllerBusyTime = "ControllerBusyTime";

        /// <summary>
        /// Defines the fixed critical composite temperature time value used by this component.
        /// </summary>
        public const string CriticalCompositeTemperatureTime = "CriticalCompositeTemperatureTime";

        /// <summary>
        /// Defines the fixed critical warning value used by this component.
        /// </summary>
        public const string CriticalWarning = "CriticalWarning";

        /// <summary>
        /// Defines the fixed cumulative program NAND pages value used by this component.
        /// </summary>
        public const string CumulativeProgramNANDPages = "CumulativeProgramNANDPages";

        /// <summary>
        /// Defines the fixed current helium level value used by this component.
        /// </summary>
        public const string CurrentHeliumLevel = "CurrentHeliumLevel";

        /// <summary>
        /// Defines the fixed DAS polarity value used by this component.
        /// </summary>
        public const string DASPolarity = "DASPolarity";

        /// <summary>
        /// Defines the expected size of the DRAM 1-bit error count.
        /// </summary>
        public const string DRAM1BitErrorCount = "DRAM1BitErrorCount";

        /// <summary>
        /// Defines the fixed data address mark error value used by this component.
        /// </summary>
        public const string DataAddressMarkError = "DataAddressMarkError";

        /// <summary>
        /// Defines the fixed device capacity value used by this component.
        /// </summary>
        public const string DeviceCapacity = "DeviceCapacity";

        /// <summary>
        /// Defines the bit shift applied when decoding disk shift.
        /// </summary>
        public const string DiskShift = "DiskShift";

        /// <summary>
        /// Defines the fixed drive life protection status value used by this component.
        /// </summary>
        public const string DriveLifeProtectionStatus = "DriveLifeProtectionStatus";

        /// <summary>
        /// Defines the expected size of ECC bit correction count.
        /// </summary>
        public const string ECCBitCorrectionCount = "ECCBitCorrectionCount";

        /// <summary>
        /// Defines the fixed ECC bits corrected value used by this component.
        /// </summary>
        public const string ECCBitsCorrected = "ECCBitsCorrected";

        /// <summary>
        /// Defines the fixed ECC cumulative threshold events value used by this component.
        /// </summary>
        public const string ECCCumulativeThresholdEvents = "ECCCumulativeThresholdEvents";

        /// <summary>
        /// Defines the fixed ECC error rate value used by this component.
        /// </summary>
        public const string ECCErrorRate = "ECCErrorRate";

        /// <summary>
        /// Defines the fixed ECC fail record value used by this component.
        /// </summary>
        public const string ECCFailRecord = "ECCFailRecord";

        /// <summary>
        /// Defines the fixed end to end error value used by this component.
        /// </summary>
        public const string EndToEndError = "EndToEndError";

        /// <summary>
        /// Defines the fixed end to end errors corrected value used by this component.
        /// </summary>
        public const string EndToEndErrorsCorrected = "EndToEndErrorsCorrected";

        /// <summary>
        /// Defines the expected size of erase fail count.
        /// </summary>
        public const string EraseFailCount = "EraseFailCount";

        /// <summary>
        /// Defines the fixed erase fail count in worst die value used by this component.
        /// </summary>
        public const string EraseFailCountInWorstDie = "EraseFailCountInWorstDie";

        /// <summary>
        /// Defines the fixed erase fail count worst case value used by this component.
        /// </summary>
        public const string EraseFailCountWorstCase = "EraseFailCountWorstCase";

        /// <summary>
        /// Defines the expected size of erase failure block count.
        /// </summary>
        public const string EraseFailureBlockCount = "EraseFailureBlockCount";

        /// <summary>
        /// Defines the expected size of error correction count.
        /// </summary>
        public const string ErrorCorrectionCount = "ErrorCorrectionCount";

        /// <summary>
        /// Defines the fixed error detection value used by this component.
        /// </summary>
        public const string ErrorDetection = "ErrorDetection";

        /// <summary>
        /// Defines the fixed firmware version value used by this component.
        /// </summary>
        public const string FirmwareVersion = "FirmwareVersion";

        /// <summary>
        /// Defines the expected size of flash read sector count.
        /// </summary>
        public const string FlashReadSectorCount = "FlashReadSectorCount";

        /// <summary>
        /// Defines the expected size of flash write sector count.
        /// </summary>
        public const string FlashWriteSectorCount = "FlashWriteSectorCount";

        /// <summary>
        /// Defines the fixed flying height value used by this component.
        /// </summary>
        public const string FlyingHeight = "FlyingHeight";

        /// <summary>
        /// Defines the fixed free fall protection value used by this component.
        /// </summary>
        public const string FreeFallProtection = "FreeFallProtection";

        /// <summary>
        /// Defines the fixed free space value used by this component.
        /// </summary>
        public const string FreeSpace = "FreeSpace";

        /// <summary>
        /// Defines the fixed GDN value used by this component.
        /// </summary>
        public const string GDN = "GDN";

        /// <summary>
        /// Defines the fixed GMR head amplitude value used by this component.
        /// </summary>
        public const string GMRHeadAmplitude = "GMRHeadAmplitude";

        /// <summary>
        /// Defines the fixed G sense error rate value used by this component.
        /// </summary>
        public const string GSenseErrorRate = "GSenseErrorRate";

        /// <summary>
        /// Defines the fixed gigabytes erased value used by this component.
        /// </summary>
        public const string GigabytesErased = "GigabytesErased";

        /// <summary>
        /// Defines the expected size of good block count system block count.
        /// </summary>
        public const string GoodBlockCountSystemBlockCount = "GoodBlockCountSystemBlockCount";

        /// <summary>
        /// Defines the fixed grown bad blocks value used by this component.
        /// </summary>
        public const string GrownBadBlocks = "GrownBadBlocks";

        /// <summary>
        /// Defines the fixed halt system ID flash ID value used by this component.
        /// </summary>
        public const string HaltSystemIDFlashID = "HaltSystemIDFlashID";

        /// <summary>
        /// Defines the fixed hardware ECC recovered value used by this component.
        /// </summary>
        public const string HardwareECCRecovered = "HardwareECCRecovered";

        /// <summary>
        /// Defines the fixed head flying hours value used by this component.
        /// </summary>
        public const string HeadFlyingHours = "HeadFlyingHours";

        /// <summary>
        /// Defines the fixed helium condition lower value used by this component.
        /// </summary>
        public const string HeliumConditionLower = "HeliumConditionLower";

        /// <summary>
        /// Defines the fixed helium condition upper value used by this component.
        /// </summary>
        public const string HeliumConditionUpper = "HeliumConditionUpper";

        /// <summary>
        /// Defines the fixed high fly writes value used by this component.
        /// </summary>
        public const string HighFlyWrites = "HighFlyWrites";

        /// <summary>
        /// Defines the fixed host data read value used by this component.
        /// </summary>
        public const string HostDataRead = "HostDataRead";

        /// <summary>
        /// Defines the fixed host data written value used by this component.
        /// </summary>
        public const string HostDataWritten = "HostDataWritten";

        /// <summary>
        /// Defines the expected size of host program page count.
        /// </summary>
        public const string HostProgramPageCount = "HostProgramPageCount";

        /// <summary>
        /// Defines the fixed host read commands value used by this component.
        /// </summary>
        public const string HostReadCommands = "HostReadCommands";

        /// <summary>
        /// Defines the fixed host write commands value used by this component.
        /// </summary>
        public const string HostWriteCommands = "HostWriteCommands";

        /// <summary>
        /// Defines the fixed I/O error detection code errors value used by this component.
        /// </summary>
        public const string IOErrorDetectionCodeErrors = "IOErrorDetectionCodeErrors";

        /// <summary>
        /// Defines the fixed in warranty value used by this component.
        /// </summary>
        public const string InWarranty = "InWarranty";

        /// <summary>
        /// Defines the expected size of the lifetime PS3 entry count.
        /// </summary>
        public const string LifetimePS3EntryCount = "LifetimePS3EntryCount";

        /// <summary>
        /// Defines the expected size of the lifetime PS4 entry count.
        /// </summary>
        public const string LifetimePS4EntryCount = "LifetimePS4EntryCount";

        /// <summary>
        /// Defines the fixed lifetime used value used by this component.
        /// </summary>
        public const string LifetimeUsed = "LifetimeUsed";

        /// <summary>
        /// Defines the fixed load friction value used by this component.
        /// </summary>
        public const string LoadFriction = "LoadFriction";

        /// <summary>
        /// Defines the fixed load in time value used by this component.
        /// </summary>
        public const string LoadInTime = "LoadInTime";

        /// <summary>
        /// Defines the expected size of load unload cycle count.
        /// </summary>
        public const string LoadUnloadCycleCount = "LoadUnloadCycleCount";

        /// <summary>
        /// Defines the fixed loaded hours value used by this component.
        /// </summary>
        public const string LoadedHours = "LoadedHours";

        /// <summary>
        /// Defines the fixed MAMR health monitor value used by this component.
        /// </summary>
        public const string MAMRHealthMonitor = "MAMRHealthMonitor";

        /// <summary>
        /// Defines the fixed max erase count of spec value used by this component.
        /// </summary>
        public const string MaxEraseCountOfSpec = "MaxEraseCountOfSpec";

        /// <summary>
        /// Defines the fixed max rated PE counts value used by this component.
        /// </summary>
        public const string MaxRatedPECounts = "MaxRatedPECounts";

        /// <summary>
        /// Defines the fixed maximum bad blocks per die value used by this component.
        /// </summary>
        public const string MaximumBadBlocksPerDie = "MaximumBadBlocksPerDie";

        /// <summary>
        /// Defines the expected size of maximum erase count.
        /// </summary>
        public const string MaximumEraseCount = "MaximumEraseCount";

        /// <summary>
        /// Defines the expected size of maximum NAND erase count.
        /// </summary>
        public const string MaximumNANDEraseCount = "MaximumNANDEraseCount";

        /// <summary>
        /// Defines the fixed maximum PE count specification value used by this component.
        /// </summary>
        public const string MaximumPECountSpecification = "MaximumPECountSpecification";

        /// <summary>
        /// Defines the fixed maximum PE cycles value used by this component.
        /// </summary>
        public const string MaximumPECycles = "MaximumPECycles";

        /// <summary>
        /// Defines the fixed media and data integrity errors value used by this component.
        /// </summary>
        public const string MediaAndDataIntegrityErrors = "MediaAndDataIntegrityErrors";

        /// <summary>
        /// Defines the fixed media wearout indicator value used by this component.
        /// </summary>
        public const string MediaWearoutIndicator = "MediaWearoutIndicator";

        /// <summary>
        /// Defines the expected size of minimum erase count.
        /// </summary>
        public const string MinimumEraseCount = "MinimumEraseCount";

        /// <summary>
        /// Defines the expected size of minimum NAND erase count.
        /// </summary>
        public const string MinimumNANDEraseCount = "MinimumNANDEraseCount";

        /// <summary>
        /// Defines the fixed minimum PE cycles value used by this component.
        /// </summary>
        public const string MinimumPECycles = "MinimumPECycles";

        /// <summary>
        /// Defines the fixed NAND temperature value used by this component.
        /// </summary>
        public const string NANDTemperature = "NANDTemperature";

        /// <summary>
        /// Defines the fixed nand data read value used by this component.
        /// </summary>
        public const string NandDataRead = "NandDataRead";

        /// <summary>
        /// Defines the fixed nand data written value used by this component.
        /// </summary>
        public const string NandDataWritten = "NandDataWritten";

        /// <summary>
        /// Defines the expected size of nand read retry count.
        /// </summary>
        public const string NandReadRetryCount = "NandReadRetryCount";

        /// <summary>
        /// Defines the fixed non 4 K aligned access value used by this component.
        /// </summary>
        public const string Non4KAlignedAccess = "Non4KAlignedAccess";

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public const string NumberOfCacheDataBlock = "NumberOfCacheDataBlock";

        /// <summary>
        /// Defines the fixed number of error information log entries value used by this component.
        /// </summary>
        public const string NumberOfErrorInformationLogEntries = "NumberOfErrorInformationLogEntries";

        /// <summary>
        /// Defines the fixed number of invalid blocks value used by this component.
        /// </summary>
        public const string NumberOfInvalidBlocks = "NumberOfInvalidBlocks";

        /// <summary>
        /// Defines the fixed offline seek performance value used by this component.
        /// </summary>
        public const string OfflineSeekPerformance = "OfflineSeekPerformance";

        /// <summary>
        /// Defines the fixed offline uncorrectable errors value used by this component.
        /// </summary>
        public const string OfflineUncorrectableErrors = "OfflineUncorrectableErrors";

        /// <summary>
        /// Defines the expected size of POR recovery count.
        /// </summary>
        public const string PORRecoveryCount = "PORRecoveryCount";

        /// <summary>
        /// Defines the fixed partial pfail value used by this component.
        /// </summary>
        public const string PartialPfail = "PartialPfail";

        /// <summary>
        /// Defines the expected size of pending sector count.
        /// </summary>
        public const string PendingSectorCount = "PendingSectorCount";

        /// <summary>
        /// Defines the expected size of percent of total erase count.
        /// </summary>
        public const string PercentOfTotalEraseCount = "PercentOfTotalEraseCount";

        /// <summary>
        /// Defines the fixed percent of total erase count BC blocks value used by this component.
        /// </summary>
        public const string PercentOfTotalEraseCountBCBlocks = "PercentOfTotalEraseCountBCBlocks";

        /// <summary>
        /// Defines the fixed percentage used value used by this component.
        /// </summary>
        public const string PercentageUsed = "PercentageUsed";

        /// <summary>
        /// Defines the expected size of power cycle count.
        /// </summary>
        public const string PowerCycleCount = "PowerCycleCount";

        /// <summary>
        /// Defines the fixed power fail backup health value used by this component.
        /// </summary>
        public const string PowerFailBackupHealth = "PowerFailBackupHealth";

        /// <summary>
        /// Defines the fixed power loss protection failure value used by this component.
        /// </summary>
        public const string PowerLossProtectionFailure = "PowerLossProtectionFailure";

        /// <summary>
        /// Defines the expected size of power off retract count.
        /// </summary>
        public const string PowerOffRetractCount = "PowerOffRetractCount";

        /// <summary>
        /// Defines the fixed power on hours value used by this component.
        /// </summary>
        public const string PowerOnHours = "PowerOnHours";

        /// <summary>
        /// Defines the expected size of program fail count.
        /// </summary>
        public const string ProgramFailCount = "ProgramFailCount";

        /// <summary>
        /// Defines the fixed program fail count in worst die value used by this component.
        /// </summary>
        public const string ProgramFailCountInWorstDie = "ProgramFailCountInWorstDie";

        /// <summary>
        /// Defines the fixed program fail count worst case value used by this component.
        /// </summary>
        public const string ProgramFailCountWorstCase = "ProgramFailCountWorstCase";

        /// <summary>
        /// Defines the expected size of program failure block count.
        /// </summary>
        public const string ProgramFailureBlockCount = "ProgramFailureBlockCount";

        /// <summary>
        /// Defines the expected size of RAID event count.
        /// </summary>
        public const string RAIDEventCount = "RAIDEventCount";

        /// <summary>
        /// Defines the expected size of RAID recovery count.
        /// </summary>
        public const string RAIDRecoveryCount = "RAIDRecoveryCount";

        /// <summary>
        /// Defines the expected size of RAID uncorrectable count.
        /// </summary>
        public const string RAIDUncorrectableCount = "RAIDUncorrectableCount";

        /// <summary>
        /// Defines the expected size of RAISEECC correctable count.
        /// </summary>
        public const string RAISEECCCorrectableCount = "RAISEECCCorrectableCount";

        /// <summary>
        /// Defines the fixed raw data error rate value used by this component.
        /// </summary>
        public const string RawDataErrorRate = "RawDataErrorRate";

        /// <summary>
        /// Defines the fixed read channel margin value used by this component.
        /// </summary>
        public const string ReadChannelMargin = "ReadChannelMargin";

        /// <summary>
        /// Defines the fixed read error rate value used by this component.
        /// </summary>
        public const string ReadErrorRate = "ReadErrorRate";

        /// <summary>
        /// Defines the fixed read error retry rate value used by this component.
        /// </summary>
        public const string ReadErrorRetryRate = "ReadErrorRetryRate";

        /// <summary>
        /// Defines the expected size of read failure block count.
        /// </summary>
        public const string ReadFailureBlockCount = "ReadFailureBlockCount";

        /// <summary>
        /// Defines the fixed reallocated NAND blocks value used by this component.
        /// </summary>
        public const string ReallocatedNANDBlocks = "ReallocatedNANDBlocks";

        /// <summary>
        /// Defines the expected size of reallocated sectors count.
        /// </summary>
        public const string ReallocatedSectorsCount = "ReallocatedSectorsCount";

        /// <summary>
        /// Defines the expected size of reallocation event count.
        /// </summary>
        public const string ReallocationEventCount = "ReallocationEventCount";

        /// <summary>
        /// Defines the fixed recalibration retries value used by this component.
        /// </summary>
        public const string RecalibrationRetries = "RecalibrationRetries";

        /// <summary>
        /// Defines the fixed remaining life value used by this component.
        /// </summary>
        public const string RemainingLife = "RemainingLife";

        /// <summary>
        /// Defines the fixed remaining spare blocks value used by this component.
        /// </summary>
        public const string RemainingSpareBlocks = "RemainingSpareBlocks";

        /// <summary>
        /// Defines the expected size of reserve block count.
        /// </summary>
        public const string ReserveBlockCount = "ReserveBlockCount";

        /// <summary>
        /// Defines the fixed reserved value used by this component.
        /// </summary>
        public const string Reserved = "Reserved";

        /// <summary>
        /// Defines the expected size of retired block count.
        /// </summary>
        public const string RetiredBlockCount = "RetiredBlockCount";

        /// <summary>
        /// Defines the fixed run out cancel value used by this component.
        /// </summary>
        public const string RunOutCancel = "RunOutCancel";

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public const string RuntimeBadBlock = "RuntimeBadBlock";

        /// <summary>
        /// Defines the expected size of SATA downshift count.
        /// </summary>
        public const string SATADownshiftCount = "SATADownshiftCount";

        /// <summary>
        /// Defines the expected size of SATA physical error count.
        /// </summary>
        public const string SATAPhysicalErrorCount = "SATAPhysicalErrorCount";

        /// <summary>
        /// Defines the fixed SATAR errors value used by this component.
        /// </summary>
        public const string SATARErrors = "SATARErrors";

        /// <summary>
        /// Defines the expected size of SLC average erase count.
        /// </summary>
        public const string SLCAverageEraseCount = "SLCAverageEraseCount";

        /// <summary>
        /// Defines the fixed SLC cache value used by this component.
        /// </summary>
        public const string SLCCache = "SLCCache";

        /// <summary>
        /// Defines the expected size of SLC maximum erase count.
        /// </summary>
        public const string SLCMaximumEraseCount = "SLCMaximumEraseCount";

        /// <summary>
        /// Defines the expected size of SLC minimum erase count.
        /// </summary>
        public const string SLCMinimumEraseCount = "SLCMinimumEraseCount";

        /// <summary>
        /// Defines the expected size of SLC total erase count.
        /// </summary>
        public const string SLCTotalEraseCount = "SLCTotalEraseCount";

        /// <summary>
        /// Defines the fixed SPI tests remaining value used by this component.
        /// </summary>
        public const string SPITestsRemaining = "SPITestsRemaining";

        /// <summary>
        /// Defines the fixed SSD mode status value used by this component.
        /// </summary>
        public const string SSDModeStatus = "SSDModeStatus";

        /// <summary>
        /// Defines the fixed SSD protect mode value used by this component.
        /// </summary>
        public const string SSDProtectMode = "SSDProtectMode";

        /// <summary>
        /// Defines the fixed seek error rate value used by this component.
        /// </summary>
        public const string SeekErrorRate = "SeekErrorRate";

        /// <summary>
        /// Defines the fixed seek time performance value used by this component.
        /// </summary>
        public const string SeekTimePerformance = "SeekTimePerformance";

        /// <summary>
        /// Defines the fixed shock during write value used by this component.
        /// </summary>
        public const string ShockDuringWrite = "ShockDuringWrite";

        /// <summary>
        /// Defines the expected size of shock event count.
        /// </summary>
        public const string ShockEventCount = "ShockEventCount";

        /// <summary>
        /// Defines the fixed simple read retry attempts value used by this component.
        /// </summary>
        public const string SimpleReadRetryAttempts = "SimpleReadRetryAttempts";

        /// <summary>
        /// Defines the fixed soft ECC correction value used by this component.
        /// </summary>
        public const string SoftECCCorrection = "SoftECCCorrection";

        /// <summary>
        /// Defines the fixed soft read error rate value used by this component.
        /// </summary>
        public const string SoftReadErrorRate = "SoftReadErrorRate";

        /// <summary>
        /// Defines the fixed soft read error rate stab value used by this component.
        /// </summary>
        public const string SoftReadErrorRateStab = "SoftReadErrorRateStab";

        /// <summary>
        /// Defines the fixed spare blocks available value used by this component.
        /// </summary>
        public const string SpareBlocksAvailable = "SpareBlocksAvailable";

        /// <summary>
        /// Defines the fixed spin buzz value used by this component.
        /// </summary>
        public const string SpinBuzz = "SpinBuzz";

        /// <summary>
        /// Defines the fixed spin high current value used by this component.
        /// </summary>
        public const string SpinHighCurrent = "SpinHighCurrent";

        /// <summary>
        /// Defines the expected size of spin retry count.
        /// </summary>
        public const string SpinRetryCount = "SpinRetryCount";

        /// <summary>
        /// Defines the fixed spin up time value used by this component.
        /// </summary>
        public const string SpinUpTime = "SpinUpTime";

        /// <summary>
        /// Defines the expected size of start stop count.
        /// </summary>
        public const string StartStopCount = "StartStopCount";

        /// <summary>
        /// Defines the expected size of successful RAIN recovery count.
        /// </summary>
        public const string SuccessfulRAINRecoveryCount = "SuccessfulRAINRecoveryCount";

        /// <summary>
        /// Defines the fixed super cap status value used by this component.
        /// </summary>
        public const string SuperCapStatus = "SuperCapStatus";

        /// <summary>
        /// Defines the fixed temperature value used by this component.
        /// </summary>
        public const string Temperature = "Temperature";

        /// <summary>
        /// Defines the fixed temperature sensor 1 value used by this component.
        /// </summary>
        public const string TemperatureSensor1 = "TemperatureSensor1";

        /// <summary>
        /// Defines the fixed temperature sensor 2 value used by this component.
        /// </summary>
        public const string TemperatureSensor2 = "TemperatureSensor2";

        /// <summary>
        /// Defines the fixed temperature sensor 3 value used by this component.
        /// </summary>
        public const string TemperatureSensor3 = "TemperatureSensor3";

        /// <summary>
        /// Defines the fixed temperature sensor 4 value used by this component.
        /// </summary>
        public const string TemperatureSensor4 = "TemperatureSensor4";

        /// <summary>
        /// Defines the fixed temperature sensor 5 value used by this component.
        /// </summary>
        public const string TemperatureSensor5 = "TemperatureSensor5";

        /// <summary>
        /// Defines the fixed temperature sensor 6 value used by this component.
        /// </summary>
        public const string TemperatureSensor6 = "TemperatureSensor6";

        /// <summary>
        /// Defines the fixed temperature sensor 7 value used by this component.
        /// </summary>
        public const string TemperatureSensor7 = "TemperatureSensor7";

        /// <summary>
        /// Defines the fixed temperature sensor 8 value used by this component.
        /// </summary>
        public const string TemperatureSensor8 = "TemperatureSensor8";

        /// <summary>
        /// Defines the fixed thermal asperity rate value used by this component.
        /// </summary>
        public const string ThermalAsperityRate = "ThermalAsperityRate";

        /// <summary>
        /// Defines the expected size of thermal management temperature 1 transition count.
        /// </summary>
        public const string ThermalManagementTemperature1TransitionCount = "ThermalManagementTemperature1TransitionCount";

        /// <summary>
        /// Defines the expected size of thermal management temperature 2 transition count.
        /// </summary>
        public const string ThermalManagementTemperature2TransitionCount = "ThermalManagementTemperature2TransitionCount";

        /// <summary>
        /// Defines the fixed thermal throttle status value used by this component.
        /// </summary>
        public const string ThermalThrottleStatus = "ThermalThrottleStatus";

        /// <summary>
        /// Defines the fixed throttle statistics value used by this component.
        /// </summary>
        public const string ThrottleStatistics = "ThrottleStatistics";

        /// <summary>
        /// Defines the fixed throughput performance value used by this component.
        /// </summary>
        public const string ThroughputPerformance = "ThroughputPerformance";

        /// <summary>
        /// Defines the fixed timed workload host read write ratio value used by this component.
        /// </summary>
        public const string TimedWorkloadHostReadWriteRatio = "TimedWorkloadHostReadWriteRatio";

        /// <summary>
        /// Defines the fixed timed workload media wear value used by this component.
        /// </summary>
        public const string TimedWorkloadMediaWear = "TimedWorkloadMediaWear";

        /// <summary>
        /// Defines the fixed timed workload timer value used by this component.
        /// </summary>
        public const string TimedWorkloadTimer = "TimedWorkloadTimer";

        /// <summary>
        /// Defines the expected size of torque amplification count.
        /// </summary>
        public const string TorqueAmplificationCount = "TorqueAmplificationCount";

        /// <summary>
        /// Defines the fixed total background scan value used by this component.
        /// </summary>
        public const string TotalBackgroundScan = "TotalBackgroundScan";

        /// <summary>
        /// Defines the expected size of total background scan over limit count.
        /// </summary>
        public const string TotalBackgroundScanOverLimitCount = "TotalBackgroundScanOverLimitCount";

        /// <summary>
        /// Defines the fixed total block erase failure value used by this component.
        /// </summary>
        public const string TotalBlockEraseFailure = "TotalBlockEraseFailure";

        /// <summary>
        /// Defines the expected size of total block re map pass count.
        /// </summary>
        public const string TotalBlockReMapPassCount = "TotalBlockReMapPassCount";

        /// <summary>
        /// Defines the fixed total blocks erased value used by this component.
        /// </summary>
        public const string TotalBlocksErased = "TotalBlocksErased";

        /// <summary>
        /// Defines the fixed total bytes read value used by this component.
        /// </summary>
        public const string TotalBytesRead = "TotalBytesRead";

        /// <summary>
        /// Defines the fixed total count error bits from flash value used by this component.
        /// </summary>
        public const string TotalCountErrorBitsFromFlash = "TotalCountErrorBitsFromFlash";

        /// <summary>
        /// Defines the fixed total count read commands value used by this component.
        /// </summary>
        public const string TotalCountReadCommands = "TotalCountReadCommands";

        /// <summary>
        /// Defines the fixed total count read sectors value used by this component.
        /// </summary>
        public const string TotalCountReadSectors = "TotalCountReadSectors";

        /// <summary>
        /// Defines the fixed total count read sectors with correctable bit errors value used by this component.
        /// </summary>
        public const string TotalCountReadSectorsWithCorrectableBitErrors = "TotalCountReadSectorsWithCorrectableBitErrors";

        /// <summary>
        /// Defines the fixed total count write commands value used by this component.
        /// </summary>
        public const string TotalCountWriteCommands = "TotalCountWriteCommands";

        /// <summary>
        /// Defines the fixed total count write sectors value used by this component.
        /// </summary>
        public const string TotalCountWriteSectors = "TotalCountWriteSectors";

        /// <summary>
        /// Defines the expected size of total do ref cal count.
        /// </summary>
        public const string TotalDoRefCalCount = "TotalDoRefCalCount";

        /// <summary>
        /// Defines the expected size of total erase count.
        /// </summary>
        public const string TotalEraseCount = "TotalEraseCount";

        /// <summary>
        /// Defines the expected size of total NAND erase count.
        /// </summary>
        public const string TotalNANDEraseCount = "TotalNANDEraseCount";

        /// <summary>
        /// Defines the fixed total NAND read plane count high value used by this component.
        /// </summary>
        public const string TotalNANDReadPlaneCountHigh = "TotalNANDReadPlaneCountHigh";

        /// <summary>
        /// Defines the fixed total NAND read plane count low value used by this component.
        /// </summary>
        public const string TotalNANDReadPlaneCountLow = "TotalNANDReadPlaneCountLow";

        /// <summary>
        /// Defines the fixed total number corrected bits value used by this component.
        /// </summary>
        public const string TotalNumberCorrectedBits = "TotalNumberCorrectedBits";

        /// <summary>
        /// Defines the fixed total read failures value used by this component.
        /// </summary>
        public const string TotalReadFailures = "TotalReadFailures";

        /// <summary>
        /// Defines the expected size of total refresh ISP count.
        /// </summary>
        public const string TotalRefreshISPCount = "TotalRefreshISPCount";

        /// <summary>
        /// Defines the fixed total time thermal management temperature 1 value used by this component.
        /// </summary>
        public const string TotalTimeThermalManagementTemperature1 = "TotalTimeThermalManagementTemperature1";

        /// <summary>
        /// Defines the fixed total time thermal management temperature 2 value used by this component.
        /// </summary>
        public const string TotalTimeThermalManagementTemperature2 = "TotalTimeThermalManagementTemperature2";

        /// <summary>
        /// Defines the fixed total uncorrectable NAND reads value used by this component.
        /// </summary>
        public const string TotalUncorrectableNANDReads = "TotalUncorrectableNANDReads";

        /// <summary>
        /// Defines the expected size of unaligned access count.
        /// </summary>
        public const string UnalignedAccessCount = "UnalignedAccessCount";

        /// <summary>
        /// Defines the fixed uncorrectable errors value used by this component.
        /// </summary>
        public const string UncorrectableErrors = "UncorrectableErrors";

        /// <summary>
        /// Defines the expected size of uncorrectable sector count.
        /// </summary>
        public const string UncorrectableSectorCount = "UncorrectableSectorCount";

        /// <summary>
        /// Defines the fixed uncorrectable soft read error rate value used by this component.
        /// </summary>
        public const string UncorrectableSoftReadErrorRate = "UncorrectableSoftReadErrorRate";

        /// <summary>
        /// Defines the fixed unexpected power loss value used by this component.
        /// </summary>
        public const string UnexpectedPowerLoss = "UnexpectedPowerLoss";

        /// <summary>
        /// Defines the expected size of unsafe shutdown count.
        /// </summary>
        public const string UnsafeShutdownCount = "UnsafeShutdownCount";

        /// <summary>
        /// Defines the expected size of unused reserved block count.
        /// </summary>
        public const string UnusedReservedBlockCount = "UnusedReservedBlockCount";

        /// <summary>
        /// Defines the fixed unused spare NAND blocks value used by this component.
        /// </summary>
        public const string UnusedSpareNANDBlocks = "UnusedSpareNANDBlocks";

        /// <summary>
        /// Defines the expected size of used reserved block count.
        /// </summary>
        public const string UsedReservedBlockCount = "UsedReservedBlockCount";

        /// <summary>
        /// Defines the fixed used reserved block count worst case value used by this component.
        /// </summary>
        public const string UsedReservedBlockCountWorstCase = "UsedReservedBlockCountWorstCase";

        /// <summary>
        /// Defines the fixed used reserved block count worst die value used by this component.
        /// </summary>
        public const string UsedReservedBlockCountWorstDie = "UsedReservedBlockCountWorstDie";

        /// <summary>
        /// Defines the fixed user capacity value used by this component.
        /// </summary>
        public const string UserCapacity = "UserCapacity";

        /// <summary>
        /// Defines the fixed vendor unique value used by this component.
        /// </summary>
        public const string VendorUnique = "VendorUnique";

        /// <summary>
        /// Defines the fixed vibration during write value used by this component.
        /// </summary>
        public const string VibrationDuringWrite = "VibrationDuringWrite";

        /// <summary>
        /// Defines the fixed warning composite temperature time value used by this component.
        /// </summary>
        public const string WarningCompositeTemperatureTime = "WarningCompositeTemperatureTime";

        /// <summary>
        /// Defines the expected size of wear leveling count.
        /// </summary>
        public const string WearLevelingCount = "WearLevelingCount";

        /// <summary>
        /// Defines the fixed wear range delta value used by this component.
        /// </summary>
        public const string WearRangeDelta = "WearRangeDelta";

        /// <summary>
        /// Defines the fixed write amplification factor value used by this component.
        /// </summary>
        public const string WriteAmplificationFactor = "WriteAmplificationFactor";

        /// <summary>
        /// Defines the fixed write amplification multiplied by 100 value used by this component.
        /// </summary>
        public const string WriteAmplificationMultipliedBy100 = "WriteAmplificationMultipliedBy100";

        /// <summary>
        /// Defines the fixed write error rate value used by this component.
        /// </summary>
        public const string WriteErrorRate = "WriteErrorRate";

        /// <summary>
        /// Defines the fixed write head value used by this component.
        /// </summary>
        public const string WriteHead = "WriteHead";

        /// <summary>
        /// Defines the fixed write protect progress value used by this component.
        /// </summary>
        public const string WriteProtectProgress = "WriteProtectProgress";

        /// <summary>
        /// Defines the fixed write throttling activation flag value used by this component.
        /// </summary>
        public const string WriteThrottlingActivationFlag = "WriteThrottlingActivationFlag";

        #endregion

        #region Public

        /// <summary>
        /// Retrieves attribute name key.
        /// </summary>
        /// <param name="attributeKey">The attribute key used by the operation.</param>
        /// <returns>The requested attribute name key.</returns>
        public static string GetAttributeNameKey(string attributeKey)
        {
            return string.IsNullOrWhiteSpace(attributeKey)
                 ? string.Empty
                 : AttributePrefix + attributeKey;
        }

        #endregion
    }
}
