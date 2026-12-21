// SPDX-License-Identifier: MPL-2.0

namespace ReportCollector.Models
{
    /// <summary>
    /// Identifies the hardware categories selected for a report.
    /// </summary>
    [Flags]
    internal enum ReportHardwareCategories
    {
        /// <summary>
        /// Selects no hardware.
        /// </summary>
        None = 0,

        /// <summary>
        /// Selects ACPI thermal zones.
        /// </summary>
        ACPI = 1 << 0,

        /// <summary>
        /// Selects auxiliary controllers.
        /// </summary>
        AuxiliaryControllers = 1 << 1,

        /// <summary>
        /// Selects batteries.
        /// </summary>
        Battery = 1 << 2,

        /// <summary>
        /// Selects chipset telemetry.
        /// </summary>
        Chipset = 1 << 3,

        /// <summary>
        /// Selects cooling devices.
        /// </summary>
        Cooler = 1 << 4,

        /// <summary>
        /// Selects processors.
        /// </summary>
        CPU = 1 << 5,

        /// <summary>
        /// Selects displays.
        /// </summary>
        Display = 1 << 6,

        /// <summary>
        /// Selects embedded controllers.
        /// </summary>
        EmbeddedController = 1 << 7,

        /// <summary>
        /// Selects firmware information.
        /// </summary>
        Firmware = 1 << 8,

        /// <summary>
        /// Selects graphics processors.
        /// </summary>
        GPU = 1 << 9,

        /// <summary>
        /// Selects other mainboard sensors.
        /// </summary>
        Mainboard = 1 << 10,

        /// <summary>
        /// Selects system memory, modules and memory controllers.
        /// </summary>
        Memory = 1 << 11,

        /// <summary>
        /// Selects network adapters.
        /// </summary>
        Network = 1 << 12,

        /// <summary>
        /// Selects power monitors.
        /// </summary>
        PowerMonitor = 1 << 13,

        /// <summary>
        /// Selects power supplies.
        /// </summary>
        PSU = 1 << 14,

        /// <summary>
        /// Selects storage devices.
        /// </summary>
        Storage = 1 << 15,

        /// <summary>
        /// Selects Super I/O chips.
        /// </summary>
        SuperIO = 1 << 16,

        /// <summary>
        /// Selects uninterruptible power supplies.
        /// </summary>
        UPS = 1 << 17,

        /// <summary>
        /// Selects every supported hardware category.
        /// </summary>
        All = ACPI | AuxiliaryControllers | Battery | Chipset | Cooler | CPU | Display | EmbeddedController
            | Firmware | GPU | Mainboard | Memory | Network | PowerMonitor | PSU | Storage | SuperIO | UPS,
    }
}
