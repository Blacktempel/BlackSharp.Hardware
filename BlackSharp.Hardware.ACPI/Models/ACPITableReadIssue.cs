// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.ACPI.Models
{
    /// <summary>
    /// Describes a table or enumeration step that could not be read completely.
    /// </summary>
    public sealed class ACPITableReadIssue
    {
        #region Constructor

        /// <summary>
        /// Initializes an ACPI table read issue.
        /// </summary>
        /// <param name="name">The affected table or source.</param>
        /// <param name="reason">The reason the table could not be included.</param>
        internal ACPITableReadIssue(string name, ACPITableReadIssueReason reason)
        {
            Name   = name;
            Reason = reason;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the affected table or source.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the reason the table could not be included.
        /// </summary>
        public ACPITableReadIssueReason Reason { get; }

        #endregion
    }
}
