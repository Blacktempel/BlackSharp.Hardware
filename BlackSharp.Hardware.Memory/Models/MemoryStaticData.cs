// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory static data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryStaticData
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryStaticData"/> class.
        /// </summary>
        public MemoryStaticData()
        {
            SPDFields         = Array.Empty<MemorySPDField>();
            ExtensionProfiles = Array.Empty<MemoryExtensionProfile>();
            Voltages          = Array.Empty<MemoryVoltageData>();
            SDRAMTimings      = new MemoryTimingData();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the memory type.
        /// </summary>
        public MemoryType MemoryType { get; set; }

        /// <summary>
        /// Gets or sets the SPD memory type code.
        /// </summary>
        public byte SPDMemoryTypeCode { get; set; }

        /// <summary>
        /// Gets or sets the SPD revision.
        /// </summary>
        public string SPDRevision { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module type.
        /// </summary>
        public string ModuleType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module manufacturer identifier.
        /// </summary>
        public string ModuleManufacturerID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module manufacturer.
        /// </summary>
        public string ModuleManufacturer { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module manufacturing location.
        /// </summary>
        public string ModuleManufacturingLocation { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module manufacturing date.
        /// </summary>
        public string ModuleManufacturingDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module serial number.
        /// </summary>
        public string ModuleSerialNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module part number.
        /// </summary>
        public string ModulePartNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module revision code.
        /// </summary>
        public string ModuleRevisionCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the DRAM manufacturer identifier.
        /// </summary>
        public string DRAMManufacturerID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the DRAM manufacturer.
        /// </summary>
        public string DRAMManufacturer { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the DRAM stepping.
        /// </summary>
        public string DRAMStepping { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the SDRAM density and banks.
        /// </summary>
        public string SDRAMDensityAndBanks { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the SDRAM addressing.
        /// </summary>
        public string SDRAMAddressing { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module organization.
        /// </summary>
        public string ModuleOrganization { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the module memory bus width.
        /// </summary>
        public string ModuleMemoryBusWidth { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the voltages associated with this instance.
        /// </summary>
        public IReadOnlyList<MemoryVoltageData> Voltages { get; set; }

        /// <summary>
        /// Gets or sets the module capacity in gibibytes (GiB).
        /// </summary>
        public double? CapacityGB { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this instance has thermal sensor.
        /// </summary>
        public bool HasThermalSensor { get; set; }

        /// <summary>
        /// Gets or sets the SPD length.
        /// </summary>
        public int SPDLength { get; set; }

        /// <summary>
        /// Gets or sets the base CRC.
        /// </summary>
        public string BaseCRC { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the base CRC valid.
        /// </summary>
        public bool? BaseCRCValid { get; set; }

        /// <summary>
        /// Gets or sets the SDRAM timings.
        /// </summary>
        public MemoryTimingData SDRAMTimings { get; set; }

        /// <summary>
        /// Gets or sets the SPD fields associated with this instance.
        /// </summary>
        public IReadOnlyList<MemorySPDField> SPDFields { get; set; }

        /// <summary>
        /// Gets or sets the extension profiles associated with this instance.
        /// </summary>
        public IReadOnlyList<MemoryExtensionProfile> ExtensionProfiles { get; set; }

        #endregion
    }
}
