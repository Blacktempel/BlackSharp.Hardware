// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Localization
{
    /// <summary>
    /// Identifies localized hardware information and value texts.
    /// </summary>
    public enum HardwareTextKey
    {
        /// <summary>
        /// Identifies the ASCII signature hardware text key option.
        /// </summary>
        ASCIISignature,

        /// <summary>
        /// Labels the reported PCI controller vendor ID.
        /// </summary>
        AuthenticityControllerVendor,

        /// <summary>
        /// Labels the expected PCI controller vendor ID.
        /// </summary>
        AuthenticityExpectedControllerVendor,

        /// <summary>
        /// Labels the firmware reported in the FARM log.
        /// </summary>
        AuthenticityFarmFirmware,

        /// <summary>
        /// Labels the serial number reported in the FARM log.
        /// </summary>
        AuthenticityFarmSerial,

        /// <summary>
        /// Labels the drive's reported firmware.
        /// </summary>
        AuthenticityReportedFirmware,

        /// <summary>
        /// Labels the drive's reported serial number.
        /// </summary>
        AuthenticityReportedSerial,

        /// <summary>
        /// Labels the drive authenticity assessment.
        /// </summary>
        AuthenticityValidation,

        /// <summary>
        /// Explains a PCI controller vendor mismatch.
        /// </summary>
        AuthenticityValidationControllerMismatch,

        /// <summary>
        /// Explains a discrepancy between the reported drive identity and FARM.
        /// </summary>
        AuthenticityValidationIdentityMismatch,

        /// <summary>
        /// Explains a model and firmware combination observed on counterfeit drives.
        /// </summary>
        AuthenticityValidationKnownFirmware,

        /// <summary>
        /// Describes an assessment without a detected mismatch.
        /// </summary>
        AuthenticityValidationNoDiscrepancy,

        /// <summary>
        /// Describes an assessment without enough data.
        /// </summary>
        AuthenticityValidationUnavailable,

        /// <summary>
        /// Identifies the bad hardware text key option.
        /// </summary>
        Bad,

        /// <summary>
        /// Identifies the baseboard count hardware text key option.
        /// </summary>
        BaseboardCount,

        /// <summary>
        /// Identifies the base CRC hardware text key option.
        /// </summary>
        BaseCRC,

        /// <summary>
        /// Identifies the battery hardware text key option.
        /// </summary>
        Battery,

        /// <summary>
        /// Identifies the battery tag hardware text key option.
        /// </summary>
        BatteryTag,

        /// <summary>
        /// Identifies the boolean false hardware text key option.
        /// </summary>
        BooleanFalse,

        /// <summary>
        /// Identifies the boolean true hardware text key option.
        /// </summary>
        BooleanTrue,

        /// <summary>
        /// Identifies the localized boolean unit.
        /// </summary>
        BooleanUnit,

        /// <summary>
        /// Identifies the capabilities hardware text key option.
        /// </summary>
        Capabilities,

        /// <summary>
        /// Identifies the capacity hardware text key option.
        /// </summary>
        Capacity,

        /// <summary>
        /// Identifies the CAS latencies supported hardware text key option.
        /// </summary>
        CASLatenciesSupported,

        /// <summary>
        /// Identifies the caution hardware text key option.
        /// </summary>
        Caution,

        /// <summary>
        /// Identifies the chemistry hardware text key option.
        /// </summary>
        Chemistry,

        /// <summary>
        /// Identifies the chemistry alkaline manganese hardware text key option.
        /// </summary>
        ChemistryAlkalineManganese,

        /// <summary>
        /// Identifies the chemistry lead acid hardware text key option.
        /// </summary>
        ChemistryLeadAcid,

        /// <summary>
        /// Identifies the chemistry lithium ion hardware text key option.
        /// </summary>
        ChemistryLithiumIon,

        /// <summary>
        /// Identifies the chemistry nickel cadmium hardware text key option.
        /// </summary>
        ChemistryNickelCadmium,

        /// <summary>
        /// Identifies the chemistry nickel metal hydride hardware text key option.
        /// </summary>
        ChemistryNickelMetalHydride,

        /// <summary>
        /// Identifies the chemistry nickel zinc hardware text key option.
        /// </summary>
        ChemistryNickelZinc,

        /// <summary>
        /// Identifies the critical temperature hardware text key option.
        /// </summary>
        CriticalTemperature,

        /// <summary>
        /// Identifies the cycle count hardware text key option.
        /// </summary>
        CycleCount,

        /// <summary>
        /// Identifies the safety notice for global Dell firmware fan control.
        /// </summary>
        DellGlobalFanControlSafetyNote,

        /// <summary>
        /// Identifies the DMI revision hardware text key option.
        /// </summary>
        DMIRevision,

        /// <summary>
        /// Identifies the DRAM manufacturer hardware text key option.
        /// </summary>
        DRAMManufacturer,

        /// <summary>
        /// Identifies the DRAM stepping hardware text key option.
        /// </summary>
        DRAMStepping,

        /// <summary>
        /// Identifies the drive letter hardware text key option.
        /// </summary>
        DriveLetter,

        /// <summary>
        /// Identifies the endurant hardware text key option.
        /// </summary>
        Endurant,

        /// <summary>
        /// Identifies the notice used when fan-control configuration writes are disabled in the options.
        /// </summary>
        FanControlConfigurationWritesDisabledByOptions,

        /// <summary>
        /// Identifies the notice used when fan-control writes are disabled in the options.
        /// </summary>
        FanControlWritesDisabledByOptions,

        /// <summary>
        /// Identifies the notice used when fan-control writes are limited to validated operations.
        /// </summary>
        FanControlWritesLimited,

        /// <summary>
        /// Identifies the notice used when fan-control writes are unavailable.
        /// </summary>
        FanControlWritesUnavailable,

        /// <summary>
        /// Identifies the notice used when fan-curve writes are disabled in the options.
        /// </summary>
        FanCurveWritesDisabledByOptions,

        /// <summary>
        /// Identifies the fields hardware text key option.
        /// </summary>
        Fields,

        /// <summary>
        /// Identifies the fine granularity refresh recovery time for 3DS different logical rank hardware text key option.
        /// </summary>
        FineGranularityRefreshRecoveryTime3DSDifferentLogicalRank,

        /// <summary>
        /// Identifies the fine time base hardware text key option.
        /// </summary>
        FineTimeBase,

        /// <summary>
        /// Identifies the firmware version hardware text key option.
        /// </summary>
        FirmwareVersion,

        /// <summary>
        /// Identifies the free space hardware text key option.
        /// </summary>
        FreeSpace,

        /// <summary>
        /// Identifies the general hardware text key option.
        /// </summary>
        General,

        /// <summary>
        /// Identifies the generic super I/O hardware text key option.
        /// </summary>
        GenericSuperIO,

        /// <summary>
        /// Identifies the good hardware text key option.
        /// </summary>
        Good,

        /// <summary>
        /// Identifies the handle hardware text key option.
        /// </summary>
        Handle,

        /// <summary>
        /// Identifies the has thermal sensor hardware text key option.
        /// </summary>
        HasThermalSensor,

        /// <summary>
        /// Identifies the health details hardware text key option.
        /// </summary>
        HealthDetails,

        /// <summary>
        /// Identifies the health status hardware text key option.
        /// </summary>
        HealthStatus,

        /// <summary>
        /// Identifies the interface hardware text key option.
        /// </summary>
        Interface,

        /// <summary>
        /// Identifies the is rechargeable hardware text key option.
        /// </summary>
        IsRechargeable,

        /// <summary>
        /// Identifies the localized PCI Express lane unit.
        /// </summary>
        LaneUnit,

        /// <summary>
        /// Describes Legion RPM targets and the retained high-temperature curve point.
        /// </summary>
        LegionFanControlSafetyNote,

        /// <summary>
        /// Identifies the length hardware text key option.
        /// </summary>
        Length,

        /// <summary>
        /// Identifies the manufacturing hardware text key option.
        /// </summary>
        Manufacturing,

        /// <summary>
        /// Identifies the maximum cycle time hardware text key option.
        /// </summary>
        MaximumCycleTime,

        /// <summary>
        /// Identifies the medium time base hardware text key option.
        /// </summary>
        MediumTimeBase,

        /// <summary>
        /// Identifies the memory controller hardware text key option.
        /// </summary>
        MemoryController,

        /// <summary>
        /// Identifies the memory type hardware text key option.
        /// </summary>
        MemoryType,

        /// <summary>
        /// Identifies the minimum activate to activate delay different bank group hardware text key option.
        /// </summary>
        MinimumActivateToActivateDelayDifferentBankGroup,

        /// <summary>
        /// Identifies the minimum activate to activate delay same bank group hardware text key option.
        /// </summary>
        MinimumActivateToActivateDelaySameBankGroup,

        /// <summary>
        /// Identifies the minimum activate to activate delay time hardware text key option.
        /// </summary>
        MinimumActivateToActivateDelayTime,

        /// <summary>
        /// Identifies the minimum active to active refresh delay time hardware text key option.
        /// </summary>
        MinimumActiveToActiveRefreshDelayTime,

        /// <summary>
        /// Identifies the minimum active to precharge delay time hardware text key option.
        /// </summary>
        MinimumActiveToPrechargeDelayTime,

        /// <summary>
        /// Identifies the minimum CAS latency time hardware text key option.
        /// </summary>
        MinimumCASLatencyTime,

        /// <summary>
        /// Identifies the minimum CAS to CAS delay same bank group hardware text key option.
        /// </summary>
        MinimumCASToCASDelaySameBankGroup,

        /// <summary>
        /// Identifies the minimum cycle time hardware text key option.
        /// </summary>
        MinimumCycleTime,

        /// <summary>
        /// Identifies the minimum four activate window time hardware text key option.
        /// </summary>
        MinimumFourActivateWindowTime,

        /// <summary>
        /// Identifies the minimum RAS to CAS delay time hardware text key option.
        /// </summary>
        MinimumRASToCASDelayTime,

        /// <summary>
        /// Identifies the minimum read to precharge time hardware text key option.
        /// </summary>
        MinimumReadToPrechargeTime,

        /// <summary>
        /// Identifies the minimum refresh recovery delay time hardware text key option.
        /// </summary>
        MinimumRefreshRecoveryDelayTime,

        /// <summary>
        /// Identifies the minimum refresh recovery delay time 1 hardware text key option.
        /// </summary>
        MinimumRefreshRecoveryDelayTime1,

        /// <summary>
        /// Identifies the minimum refresh recovery delay time 2 hardware text key option.
        /// </summary>
        MinimumRefreshRecoveryDelayTime2,

        /// <summary>
        /// Identifies the minimum refresh recovery delay time 4 hardware text key option.
        /// </summary>
        MinimumRefreshRecoveryDelayTime4,

        /// <summary>
        /// Identifies the minimum row precharge delay time hardware text key option.
        /// </summary>
        MinimumRowPrechargeDelayTime,

        /// <summary>
        /// Identifies the minimum write recovery time hardware text key option.
        /// </summary>
        MinimumWriteRecoveryTime,

        /// <summary>
        /// Identifies the minimum write to read time hardware text key option.
        /// </summary>
        MinimumWriteToReadTime,

        /// <summary>
        /// Identifies the minimum write to read time different bank group hardware text key option.
        /// </summary>
        MinimumWriteToReadTimeDifferentBankGroup,

        /// <summary>
        /// Identifies the minimum write to read time same bank group hardware text key option.
        /// </summary>
        MinimumWriteToReadTimeSameBankGroup,

        /// <summary>
        /// Identifies the module hardware text key option.
        /// </summary>
        Module,

        /// <summary>
        /// Identifies the module manufacturer hardware text key option.
        /// </summary>
        ModuleManufacturer,

        /// <summary>
        /// Identifies the module manufacturing date hardware text key option.
        /// </summary>
        ModuleManufacturingDate,

        /// <summary>
        /// Identifies the module manufacturing location hardware text key option.
        /// </summary>
        ModuleManufacturingLocation,

        /// <summary>
        /// Identifies the module memory bus width hardware text key option.
        /// </summary>
        ModuleMemoryBusWidth,

        /// <summary>
        /// Identifies the module organization hardware text key option.
        /// </summary>
        ModuleOrganization,

        /// <summary>
        /// Identifies the module part number hardware text key option.
        /// </summary>
        ModulePartNumber,

        /// <summary>
        /// Identifies the module revision code hardware text key option.
        /// </summary>
        ModuleRevisionCode,

        /// <summary>
        /// Identifies the module serial number hardware text key option.
        /// </summary>
        ModuleSerialNumber,

        /// <summary>
        /// Identifies the module type hardware text key option.
        /// </summary>
        ModuleType,

        /// <summary>
        /// Identifies the nominal hardware text key option.
        /// </summary>
        Nominal,

        /// <summary>
        /// Identifies the nominal voltage hardware text key option.
        /// </summary>
        NominalVoltage,

        /// <summary>
        /// Indicates that no hardware text key option is selected.
        /// </summary>
        None,

        /// <summary>
        /// Identifies the normal refresh recovery time for 3DS different logical rank hardware text key option.
        /// </summary>
        NormalRefreshRecoveryTime3DSDifferentLogicalRank,

        /// <summary>
        /// Identifies the operable hardware text key option.
        /// </summary>
        Operable,

        /// <summary>
        /// Identifies the localized packet unit.
        /// </summary>
        PacketUnit,

        /// <summary>
        /// Identifies the partition hardware text key option.
        /// </summary>
        Partition,

        /// <summary>
        /// Identifies the partitions hardware text key option.
        /// </summary>
        Partitions,

        /// <summary>
        /// Identifies the PMIC count hardware text key option.
        /// </summary>
        PMICCount,

        /// <summary>
        /// Identifies the PMIC voltage step size hardware text key option.
        /// </summary>
        PMICVoltageStepSize,

        /// <summary>
        /// Identifies the power on time hardware text key option.
        /// </summary>
        PowerOnTime,

        /// <summary>
        /// Identifies the present hardware text key option.
        /// </summary>
        Present,

        /// <summary>
        /// Identifies the profile hardware text key option.
        /// </summary>
        Profile,

        /// <summary>
        /// Identifies the profile flags hardware text key option.
        /// </summary>
        ProfileFlags,

        /// <summary>
        /// Identifies the profiles hardware text key option.
        /// </summary>
        Profiles,

        /// <summary>
        /// Identifies the profile voltages hardware text key option.
        /// </summary>
        ProfileVoltages,

        /// <summary>
        /// Identifies the localized ratio unit.
        /// </summary>
        RatioUnit,

        /// <summary>
        /// Identifies the relative capacity hardware text key option.
        /// </summary>
        RelativeCapacity,

        /// <summary>
        /// Identifies the same bank refresh recovery time hardware text key option.
        /// </summary>
        SameBankRefreshRecoveryTime,

        /// <summary>
        /// Identifies the same bank refresh recovery time for 3DS different logical rank hardware text key option.
        /// </summary>
        SameBankRefreshRecoveryTime3DSDifferentLogicalRank,

        /// <summary>
        /// Identifies the serial number hardware text key option.
        /// </summary>
        SerialNumber,

        /// <summary>
        /// Identifies the notice used when a fan control shares a firmware command.
        /// </summary>
        SharedFanControlCommand,

        /// <summary>
        /// Identifies the short term hardware text key option.
        /// </summary>
        ShortTerm,

        /// <summary>
        /// Identifies the SMART attributes hardware text key option.
        /// </summary>
        SmartAttributes,

        /// <summary>
        /// Identifies the SMBIOS hardware text key option.
        /// </summary>
        SMBIOS,

        /// <summary>
        /// Identifies the SPD hardware text key option.
        /// </summary>
        SPD,

        /// <summary>
        /// Identifies the SPD byte hardware text key option.
        /// </summary>
        SPDByte,

        /// <summary>
        /// Identifies the SPD length hardware text key option.
        /// </summary>
        SPDLength,

        /// <summary>
        /// Identifies the SPD memory type hardware text key option.
        /// </summary>
        SPDMemoryType,

        /// <summary>
        /// Identifies the SPD revision hardware text key option.
        /// </summary>
        SPDRevision,

        /// <summary>
        /// Identifies the strings hardware text key option.
        /// </summary>
        Strings,

        /// <summary>
        /// Identifies the structure hardware text key option.
        /// </summary>
        Structure,

        /// <summary>
        /// Identifies the structure count hardware text key option.
        /// </summary>
        StructureCount,

        /// <summary>
        /// Identifies the structure type hardware text key option.
        /// </summary>
        StructureType,

        /// <summary>
        /// Identifies the system battery hardware text key option.
        /// </summary>
        SystemBattery,

        /// <summary>
        /// Identifies the table length hardware text key option.
        /// </summary>
        TableLength,

        /// <summary>
        /// Identifies the timing flags hardware text key option.
        /// </summary>
        TimingFlags,

        /// <summary>
        /// Identifies the timings hardware text key option.
        /// </summary>
        Timings,

        /// <summary>
        /// Identifies the type hardware text key option.
        /// </summary>
        Type,

        /// <summary>
        /// Identifies the unique ID hardware text key option.
        /// </summary>
        UniqueID,

        /// <summary>
        /// Indicates that the hardware text key value could not be determined.
        /// </summary>
        Unknown,

        /// <summary>
        /// Labels the drive usage validation result.
        /// </summary>
        UsageValidation,

        /// <summary>
        /// Labels the baseline operating-hour counter.
        /// </summary>
        UsageValidationBaseline,

        /// <summary>
        /// Describes a discrepancy in drive operating hours.
        /// </summary>
        UsageValidationDiscrepancy,

        /// <summary>
        /// Labels the operating hours from Seagate FARM.
        /// </summary>
        UsageValidationFarm,

        /// <summary>
        /// Describes a comparison with no higher reference counter.
        /// </summary>
        UsageValidationNoDiscrepancy,

        /// <summary>
        /// Labels the operating hours from ATA Device Statistics.
        /// </summary>
        UsageValidationStatistics,

        /// <summary>
        /// Describes a comparison with insufficient data.
        /// </summary>
        UsageValidationUnavailable,

        /// <summary>
        /// Identifies the used 20 calling method hardware text key option.
        /// </summary>
        Used20CallingMethod,

        /// <summary>
        /// Identifies the version hardware text key option.
        /// </summary>
        Version,

        /// <summary>
        /// Identifies the voltage hardware text key option.
        /// </summary>
        Voltage,

        /// <summary>
        /// Identifies the voltage regulator hardware text key option.
        /// </summary>
        VoltageRegulator,

        /// <summary>
        /// Identifies the voltages hardware text key option.
        /// </summary>
        Voltages,

        /// <summary>
        /// Identifies the warning hardware text key option.
        /// </summary>
        Warning,

        /// <summary>
        /// Identifies the warning temperature hardware text key option.
        /// </summary>
        WarningTemperature,
    }
}
