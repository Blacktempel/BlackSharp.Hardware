// SPDX-License-Identifier: MPL-2.0

namespace ReportCollector.Models
{
    /// <summary>
    /// Identifies the contents of the saved report file.
    /// </summary>
    internal enum ReportCollectionOutcome
    {
        /// <summary>
        /// The file contains the collected hardware report.
        /// </summary>
        HardwareReport,

        /// <summary>
        /// The file contains diagnostics for a failed collection.
        /// </summary>
        FailureReport
    }
}
