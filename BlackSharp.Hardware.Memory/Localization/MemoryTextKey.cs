// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Localization
{
    /// <summary>
    /// Identifies localized memory-specific texts by stable keys.
    /// </summary>
    public enum MemoryTextKey
    {
        /// <summary>
        /// Identifies the category base memory text key option.
        /// </summary>
        CategoryBase,

        /// <summary>
        /// Identifies the category connector memory text key option.
        /// </summary>
        CategoryConnector,

        /// <summary>
        /// Identifies the category extended memory text key option.
        /// </summary>
        CategoryExtended,

        /// <summary>
        /// Identifies the base module type section memory text key option.
        /// </summary>
        BaseModuleTypeSection,

        /// <summary>
        /// Identifies the common module parameters memory text key option.
        /// </summary>
        CommonModuleParameters,

        /// <summary>
        /// Identifies the connector to SDRAM bit mapping memory text key option.
        /// </summary>
        ConnectorToSDRAMBitMapping,

        /// <summary>
        /// Identifies the CRC memory text key option.
        /// </summary>
        CRC,

        /// <summary>
        /// Identifies the CRC for base configuration section memory text key option.
        /// </summary>
        CRCForBaseConfigurationSection,

        /// <summary>
        /// Identifies the CRC for SPD bytes 0 to 509 memory text key option.
        /// </summary>
        CRCForSPDBytes0To509,

        /// <summary>
        /// Identifies the DRAM device type memory text key option.
        /// </summary>
        DRAMDeviceType,

        /// <summary>
        /// Identifies the DRAM manufacturer ID memory text key option.
        /// </summary>
        DRAMManufacturerID,

        /// <summary>
        /// Identifies the extended function parameter block memory text key option.
        /// </summary>
        ExtendedFunctionParameterBlock,

        /// <summary>
        /// Identifies the extended module type memory text key option.
        /// </summary>
        ExtendedModuleType,

        /// <summary>
        /// Identifies the fine timebase dividend divisor memory text key option.
        /// </summary>
        FineTimebaseDividendDivisor,

        /// <summary>
        /// Identifies the fine timing offsets memory text key option.
        /// </summary>
        FineTimingOffsets,

        /// <summary>
        /// Identifies the first SDRAM addressing memory text key option.
        /// </summary>
        FirstSDRAMAddressing,

        /// <summary>
        /// Identifies the first SDRAM bank groups and banks per bank group memory text key option.
        /// </summary>
        FirstSDRAMBankGroupsAndBanksPerBankGroup,

        /// <summary>
        /// Identifies the first SDRAM density and package memory text key option.
        /// </summary>
        FirstSDRAMDensityAndPackage,

        /// <summary>
        /// Identifies the first SDRAMIO width memory text key option.
        /// </summary>
        FirstSDRAMIOWidth,

        /// <summary>
        /// Identifies the key byte host bus command protocol type memory text key option.
        /// </summary>
        KeyByteHostBusCommandProtocolType,

        /// <summary>
        /// Identifies the key byte module type memory text key option.
        /// </summary>
        KeyByteModuleType,

        /// <summary>
        /// Identifies the medium timebase dividend memory text key option.
        /// </summary>
        MediumTimebaseDividend,

        /// <summary>
        /// Identifies the medium timebase divisor memory text key option.
        /// </summary>
        MediumTimebaseDivisor,

        /// <summary>
        /// Identifies the module manufacturer ID memory text key option.
        /// </summary>
        ModuleManufacturerID,

        /// <summary>
        /// Identifies the module nominal voltage memory text key option.
        /// </summary>
        ModuleNominalVoltage,

        /// <summary>
        /// Identifies the module thermal sensor memory text key option.
        /// </summary>
        ModuleThermalSensor,

        /// <summary>
        /// Identifies the module type specific section memory text key option.
        /// </summary>
        ModuleTypeSpecificSection,

        /// <summary>
        /// Identifies the number of bytes in SPD device and beta level memory text key option.
        /// </summary>
        NumberOfBytesInSPDDeviceAndBetaLevel,

        /// <summary>
        /// Identifies the number of SPD bytes used and SPD device size memory text key option.
        /// </summary>
        NumberOfSPDBytesUsedAndSPDDeviceSize,

        /// <summary>
        /// Identifies the number of SPD bytes written device size and CRC coverage memory text key option.
        /// </summary>
        NumberOfSPDBytesWrittenDeviceSizeAndCRCCoverage,

        /// <summary>
        /// Identifies the other SDRAM optional features memory text key option.
        /// </summary>
        OtherSDRAMOptionalFeatures,

        /// <summary>
        /// Identifies the refresh management and adaptive refresh management memory text key option.
        /// </summary>
        RefreshManagementAndAdaptiveRefreshManagement,

        /// <summary>
        /// Identifies the SDRAM activation counting fault handling and temperature sense memory text key option.
        /// </summary>
        SDRAMActivationCountingFaultHandlingAndTemperatureSense,

        /// <summary>
        /// Identifies the SDRAM addressing memory text key option.
        /// </summary>
        SDRAMAddressing,

        /// <summary>
        /// Identifies the SDRAM BL32 and post-package repair memory text key option.
        /// </summary>
        SDRAMBL32AndPostPackageRepair,

        /// <summary>
        /// Identifies the SDRAM density and banks memory text key option.
        /// </summary>
        SDRAMDensityAndBanks,

        /// <summary>
        /// Identifies the SDRAM device type memory text key option.
        /// </summary>
        SDRAMDeviceType,

        /// <summary>
        /// Identifies the SDRAM duty cycle adjuster and partial array self refresh memory text key option.
        /// </summary>
        SDRAMDutyCycleAdjusterAndPartialArraySelfRefresh,

        /// <summary>
        /// Identifies the SDRAM maximum activate count memory text key option.
        /// </summary>
        SDRAMMaximumActivateCount,

        /// <summary>
        /// Identifies the SDRAM nominal voltage VDD memory text key option.
        /// </summary>
        SDRAMNominalVoltageVDD,

        /// <summary>
        /// Identifies the SDRAM nominal voltage VDDQ memory text key option.
        /// </summary>
        SDRAMNominalVoltageVDDQ,

        /// <summary>
        /// Identifies the SDRAM nominal voltage VPP memory text key option.
        /// </summary>
        SDRAMNominalVoltageVPP,

        /// <summary>
        /// Identifies the SDRAM optional features memory text key option.
        /// </summary>
        SDRAMOptionalFeatures,

        /// <summary>
        /// Identifies the SDRAM package type memory text key option.
        /// </summary>
        SDRAMPackageType,

        /// <summary>
        /// Identifies the SDRAM thermal and refresh options memory text key option.
        /// </summary>
        SDRAMThermalAndRefreshOptions,

        /// <summary>
        /// Identifies the SDRAM timing memory text key option.
        /// </summary>
        SDRAMTiming,

        /// <summary>
        /// Identifies the second SDRAM addressing memory text key option.
        /// </summary>
        SecondSDRAMAddressing,

        /// <summary>
        /// Identifies the second SDRAM bank groups and banks per bank group memory text key option.
        /// </summary>
        SecondSDRAMBankGroupsAndBanksPerBankGroup,

        /// <summary>
        /// Identifies the second SDRAM density and package memory text key option.
        /// </summary>
        SecondSDRAMDensityAndPackage,

        /// <summary>
        /// Identifies the second SDRAMIO width memory text key option.
        /// </summary>
        SecondSDRAMIOWidth,

        /// <summary>
        /// Identifies the secondary SDRAM package type memory text key option.
        /// </summary>
        SecondarySDRAMPackageType,

        /// <summary>
        /// Identifies the secondary timing parameters memory text key option.
        /// </summary>
        SecondaryTimingParameters,

        /// <summary>
        /// Identifies the SPD revision for base configuration parameters memory text key option.
        /// </summary>
        SPDRevisionForBaseConfigurationParameters,

        /// <summary>
        /// Identifies the SPD revision for standard module parameters memory text key option.
        /// </summary>
        SPDRevisionForStandardModuleParameters,

        /// <summary>
        /// Identifies the standard module parameters memory text key option.
        /// </summary>
        StandardModuleParameters,

        /// <summary>
        /// Identifies the timebases memory text key option.
        /// </summary>
        Timebases,

        /// <summary>
        /// Identifies the TRA smin and TR cmin memory text key option.
        /// </summary>
        TRASminAndTRCmin,
    }
}
