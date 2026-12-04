// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Constants
{
    /// <summary>
    /// Provides the hardware monitor provider names implementation used by the hardware monitoring system.
    /// </summary>
    public static class HardwareMonitorProviderNames
    {
        #region Fields

        /// <summary>
        /// Identifies the ACPI thermal-zone provider.
        /// </summary>
        public const string ACPI                 = nameof(ACPI                );

        /// <summary>
        /// Defines the fixed auxiliary controllers value used by this component.
        /// </summary>
        public const string AuxiliaryControllers = nameof(AuxiliaryControllers);

        /// <summary>
        /// Defines the fixed battery value used by this component.
        /// </summary>
        public const string Battery              = nameof(Battery             );

        /// <summary>
        /// Defines the fixed chipset value used by this component.
        /// </summary>
        public const string Chipset              = nameof(Chipset             );

        /// <summary>
        /// Defines the fixed cooler value used by this component.
        /// </summary>
        public const string Cooler               = nameof(Cooler              );

        /// <summary>
        /// Defines the fixed CPU value used by this component.
        /// </summary>
        public const string CPU                  = nameof(CPU                 );

        /// <summary>
        /// Defines the fixed display value used by this component.
        /// </summary>
        public const string Display              = nameof(Display             );

        /// <summary>
        /// Defines the fixed embedded controller value used by this component.
        /// </summary>
        public const string EmbeddedController   = nameof(EmbeddedController  );

        /// <summary>
        /// Defines the fixed GPU value used by this component.
        /// </summary>
        public const string GPU                  = nameof(GPU                 );

        /// <summary>
        /// Defines the fixed mainboard value used by this component.
        /// </summary>
        public const string Mainboard            = nameof(Mainboard           );

        /// <summary>
        /// Defines the fixed memory value used by this component.
        /// </summary>
        public const string Memory               = nameof(Memory              );

        /// <summary>
        /// Identifies BMC SPD diagnostics.
        /// </summary>
        public const string MemoryBmcSpd         = nameof(MemoryBmcSpd        );

        /// <summary>
        /// Defines the fixed memory controller value used by this component.
        /// </summary>
        public const string MemoryController     = nameof(MemoryController    );

        /// <summary>
        /// Defines the fixed network value used by this component.
        /// </summary>
        public const string Network              = nameof(Network             );

        /// <summary>
        /// Identifies network-controller thermal telemetry.
        /// </summary>
        public const string NetworkThermal       = nameof(NetworkThermal      );

        /// <summary>
        /// Defines the fixed power monitor value used by this component.
        /// </summary>
        public const string PowerMonitor         = nameof(PowerMonitor        );

        /// <summary>
        /// Defines the fixed PSU value used by this component.
        /// </summary>
        public const string PSU                  = nameof(PSU                 );

        /// <summary>
        /// Defines the fixed SMBIOS value used by this component.
        /// </summary>
        public const string SMBIOS               = nameof(SMBIOS              );

        /// <summary>
        /// Defines the fixed storage value used by this component.
        /// </summary>
        public const string Storage              = nameof(Storage             );

        /// <summary>
        /// Defines the fixed super I/O value used by this component.
        /// </summary>
        public const string SuperIO              = nameof(SuperIO             );

        /// <summary>
        /// Defines the fixed system memory value used by this component.
        /// </summary>
        public const string SystemMemory         = nameof(SystemMemory        );

        /// <summary>
        /// Defines the fixed UPS value used by this component.
        /// </summary>
        public const string UPS                  = nameof(UPS                 );

        /// <summary>
        /// Defines the fixed Other value used by this component.
        /// </summary>
        public const string Other                = nameof(Other               );

        #endregion
    }
}
