// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SMBIOS.Enums
{
    /// <summary>
    /// Defines the supported SMBIOS structure type values.
    /// </summary>
    public enum SMBIOSStructureType : byte
    {
        /// <summary>
        /// Identifies the platform firmware information SMBIOS structure type option.
        /// </summary>
        PlatformFirmwareInformation       = 0,

        /// <summary>
        /// Identifies the system information SMBIOS structure type option.
        /// </summary>
        SystemInformation                 = 1,

        /// <summary>
        /// Identifies the baseboard or module information SMBIOS structure type option.
        /// </summary>
        BaseboardOrModuleInformation      = 2,

        /// <summary>
        /// Identifies the system enclosure or chassis SMBIOS structure type option.
        /// </summary>
        SystemEnclosureOrChassis          = 3,

        /// <summary>
        /// Identifies the processor information SMBIOS structure type option.
        /// </summary>
        ProcessorInformation              = 4,

        /// <summary>
        /// Identifies the memory controller information SMBIOS structure type option.
        /// </summary>
        MemoryControllerInformation       = 5,

        /// <summary>
        /// Identifies the memory module information SMBIOS structure type option.
        /// </summary>
        MemoryModuleInformation           = 6,

        /// <summary>
        /// Identifies the cache information SMBIOS structure type option.
        /// </summary>
        CacheInformation                  = 7,

        /// <summary>
        /// Identifies the port connector information SMBIOS structure type option.
        /// </summary>
        PortConnectorInformation          = 8,

        /// <summary>
        /// Identifies the system slots SMBIOS structure type option.
        /// </summary>
        SystemSlots                       = 9,

        /// <summary>
        /// Identifies the onboard devices information SMBIOS structure type option.
        /// </summary>
        OnboardDevicesInformation         = 10,

        /// <summary>
        /// Identifies the OEM strings SMBIOS structure type option.
        /// </summary>
        OEMStrings                        = 11,

        /// <summary>
        /// Identifies the system configuration options SMBIOS structure type option.
        /// </summary>
        SystemConfigurationOptions        = 12,

        /// <summary>
        /// Identifies the firmware language information SMBIOS structure type option.
        /// </summary>
        FirmwareLanguageInformation       = 13,

        /// <summary>
        /// Identifies the group associations SMBIOS structure type option.
        /// </summary>
        GroupAssociations                 = 14,

        /// <summary>
        /// Identifies the system event log SMBIOS structure type option.
        /// </summary>
        SystemEventLog                    = 15,

        /// <summary>
        /// Identifies the physical memory array SMBIOS structure type option.
        /// </summary>
        PhysicalMemoryArray               = 16,

        /// <summary>
        /// Identifies the memory device SMBIOS structure type option.
        /// </summary>
        MemoryDevice                      = 17,

        /// <summary>
        /// Identifies the memory error information 32 bit SMBIOS structure type option.
        /// </summary>
        MemoryErrorInformation32Bit       = 18,

        /// <summary>
        /// Identifies the memory array mapped address SMBIOS structure type option.
        /// </summary>
        MemoryArrayMappedAddress          = 19,

        /// <summary>
        /// Identifies the memory device mapped address SMBIOS structure type option.
        /// </summary>
        MemoryDeviceMappedAddress         = 20,

        /// <summary>
        /// Identifies the built in pointing device SMBIOS structure type option.
        /// </summary>
        BuiltInPointingDevice             = 21,

        /// <summary>
        /// Identifies the portable battery SMBIOS structure type option.
        /// </summary>
        PortableBattery                   = 22,

        /// <summary>
        /// Identifies the system reset SMBIOS structure type option.
        /// </summary>
        SystemReset                       = 23,

        /// <summary>
        /// Identifies the hardware security SMBIOS structure type option.
        /// </summary>
        HardwareSecurity                  = 24,

        /// <summary>
        /// Identifies the system power controls SMBIOS structure type option.
        /// </summary>
        SystemPowerControls               = 25,

        /// <summary>
        /// Identifies the voltage probe SMBIOS structure type option.
        /// </summary>
        VoltageProbe                      = 26,

        /// <summary>
        /// Identifies the cooling device SMBIOS structure type option.
        /// </summary>
        CoolingDevice                     = 27,

        /// <summary>
        /// Identifies the temperature probe SMBIOS structure type option.
        /// </summary>
        TemperatureProbe                  = 28,

        /// <summary>
        /// Identifies the electrical current probe SMBIOS structure type option.
        /// </summary>
        ElectricalCurrentProbe            = 29,

        /// <summary>
        /// Identifies the out of band remote access SMBIOS structure type option.
        /// </summary>
        OutOfBandRemoteAccess             = 30,

        /// <summary>
        /// Identifies the boot integrity services entry point SMBIOS structure type option.
        /// </summary>
        BootIntegrityServicesEntryPoint   = 31,

        /// <summary>
        /// Identifies the system boot information SMBIOS structure type option.
        /// </summary>
        SystemBootInformation             = 32,

        /// <summary>
        /// Identifies the memory error information 64 bit SMBIOS structure type option.
        /// </summary>
        MemoryErrorInformation64Bit       = 33,

        /// <summary>
        /// Identifies the management device SMBIOS structure type option.
        /// </summary>
        ManagementDevice                  = 34,

        /// <summary>
        /// Identifies the management device component SMBIOS structure type option.
        /// </summary>
        ManagementDeviceComponent         = 35,

        /// <summary>
        /// Identifies the management device threshold data SMBIOS structure type option.
        /// </summary>
        ManagementDeviceThresholdData     = 36,

        /// <summary>
        /// Identifies the memory channel SMBIOS structure type option.
        /// </summary>
        MemoryChannel                     = 37,

        /// <summary>
        /// Identifies the IPMI device information SMBIOS structure type option.
        /// </summary>
        IPMIDeviceInformation             = 38,

        /// <summary>
        /// Identifies the system power supply SMBIOS structure type option.
        /// </summary>
        SystemPowerSupply                 = 39,

        /// <summary>
        /// Identifies the additional information SMBIOS structure type option.
        /// </summary>
        AdditionalInformation             = 40,

        /// <summary>
        /// Identifies the onboard devices extended information SMBIOS structure type option.
        /// </summary>
        OnboardDevicesExtendedInformation = 41,

        /// <summary>
        /// Identifies the management controller host interface SMBIOS structure type option.
        /// </summary>
        ManagementControllerHostInterface = 42,

        /// <summary>
        /// Identifies the TPM device SMBIOS structure type option.
        /// </summary>
        TPMDevice                         = 43,

        /// <summary>
        /// Identifies the processor additional information SMBIOS structure type option.
        /// </summary>
        ProcessorAdditionalInformation    = 44,

        /// <summary>
        /// Identifies the firmware inventory information SMBIOS structure type option.
        /// </summary>
        FirmwareInventoryInformation      = 45,

        /// <summary>
        /// Identifies the string property SMBIOS structure type option.
        /// </summary>
        StringProperty                    = 46,

        /// <summary>
        /// Identifies the inactive SMBIOS structure type option.
        /// </summary>
        Inactive                          = 126,

        /// <summary>
        /// Identifies the end of table SMBIOS structure type option.
        /// </summary>
        EndOfTable                        = 127,

        /// <summary>
        /// Identifies the OEM specific start SMBIOS structure type option.
        /// </summary>
        OEMSpecificStart                  = 128,

        /// <summary>
        /// Identifies the OEM specific end SMBIOS structure type option.
        /// </summary>
        OEMSpecificEnd                    = 255,
    }
}
