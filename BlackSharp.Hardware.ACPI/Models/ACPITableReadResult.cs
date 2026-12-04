// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.ACPI.Models
{
    /// <summary>
    /// Contains the available raw ACPI tables and any gaps in the snapshot.
    /// </summary>
    public sealed class ACPITableReadResult
    {
        #region Constructor

        /// <summary>
        /// Initializes a raw ACPI table snapshot.
        /// </summary>
        /// <param name="tables">The successfully read tables.</param>
        /// <param name="issues">Failures or omissions encountered while reading.</param>
        internal ACPITableReadResult(IReadOnlyList<ACPITable> tables, IReadOnlyList<ACPITableReadIssue> issues)
        {
            Tables = tables;
            Issues = issues;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the tables that were read successfully.
        /// </summary>
        public IReadOnlyList<ACPITable> Tables { get; }

        /// <summary>
        /// Gets failures and known omissions in the snapshot.
        /// </summary>
        public IReadOnlyList<ACPITableReadIssue> Issues { get; }

        /// <summary>
        /// Gets whether all tables exposed by the selected operating-system paths were read.
        /// </summary>
        public bool IsComplete => Issues.Count == 0;

        #endregion
    }
}
