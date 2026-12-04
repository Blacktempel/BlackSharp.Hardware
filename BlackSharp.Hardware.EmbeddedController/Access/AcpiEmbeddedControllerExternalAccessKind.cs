// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Defines the supported ACPI embedded controller external access kind values.
    /// </summary>
    public enum AcpiEmbeddedControllerExternalAccessKind
    {
        /// <summary>
        /// Indicates that no ACPI embedded controller external access kind option is selected.
        /// </summary>
        None                      = 0,

        /// <summary>
        /// Identifies the vendor mailbox ACPI embedded controller external access kind option.
        /// </summary>
        VendorMailbox             = 1,

        /// <summary>
        /// Identifies the firmware table ACPI embedded controller external access kind option.
        /// </summary>
        FirmwareTable             = 2,

        /// <summary>
        /// Identifies the mapped memory ACPI embedded controller external access kind option.
        /// </summary>
        MappedMemory              = 3,

        /// <summary>
        /// Identifies the port I/O ACPI embedded controller external access kind option.
        /// </summary>
        PortIo                    = 4,

        /// <summary>
        /// Identifies the PCI configuration ACPI embedded controller external access kind option.
        /// </summary>
        PciConfiguration          = 5,

        /// <summary>
        /// Identifies the embedded controller command ACPI embedded controller external access kind option.
        /// </summary>
        EmbeddedControllerCommand = 6,

        /// <summary>
        /// Identifies the indexed port I/O ACPI embedded controller external access kind option.
        /// </summary>
        IndexedPortIo             = 7,

        /// <summary>
        /// Identifies the SMI call ACPI embedded controller external access kind option.
        /// </summary>
        SmiCall                   = 8,
    }
}
