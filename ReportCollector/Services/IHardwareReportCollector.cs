// SPDX-License-Identifier: MPL-2.0

using ReportCollector.Models;

namespace ReportCollector.Services
{
    /// <summary>
    /// Collects a local hardware report.
    /// </summary>
    internal interface IHardwareReportCollector
    {
        #region Public

        /// <summary>
        /// Collects the selected hardware data and saves the report.
        /// </summary>
        /// <param name="request">The hardware selection and reporting options.</param>
        /// <param name="reportPath">The output file path.</param>
        /// <param name="progress">The recipient of status messages, or <see langword="null"/>.</param>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>The kind of report saved to the selected path.</returns>
        Task<ReportCollectionOutcome> CollectAsync(ReportCollectionRequest request, string reportPath,
            IProgress<string> progress, CancellationToken cancellationToken);

        #endregion
    }
}
