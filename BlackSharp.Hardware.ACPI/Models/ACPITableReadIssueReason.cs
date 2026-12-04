// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.ACPI.Models
{
    /// <summary>
    /// Identifies why an ACPI table snapshot is incomplete.
    /// </summary>
    public enum ACPITableReadIssueReason
    {
        /// <summary>
        /// The operating system does not expose ACPI tables through the supported read path.
        /// </summary>
        UnsupportedPlatform,

        /// <summary>
        /// The source could not be enumerated.
        /// </summary>
        EnumerationFailed,

        /// <summary>
        /// A table could not be read.
        /// </summary>
        ReadFailed,

        /// <summary>
        /// The table is larger than the allowed diagnostic limit.
        /// </summary>
        TooLarge,

        /// <summary>
        /// A returned table does not contain a valid ACPI header.
        /// </summary>
        InvalidTable,

        /// <summary>
        /// Some identically named tables cannot be retrieved individually.
        /// </summary>
        MissingInstances,
    }
}
