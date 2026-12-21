// SPDX-License-Identifier: MPL-2.0

using ReportCollector.Models;

namespace ReportCollector.Services
{
    /// <summary>
    /// Defines a hardware session for one report.
    /// </summary>
    internal interface IHardwareReportSession : IDisposable
    {
        #region Public

        /// <summary>
        /// Opens a monitor for the selected hardware.
        /// </summary>
        /// <param name="request">The hardware selection and reporting options.</param>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>A task that completes after the monitor opens.</returns>
        Task OpenAsync(ReportCollectionRequest request, CancellationToken cancellationToken);

        /// <summary>
        /// Refreshes the hardware readings.
        /// </summary>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>A task that completes after the refresh.</returns>
        Task RefreshAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Renders the collected data.
        /// </summary>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>The report text.</returns>
        Task<string> GetReportAsync(CancellationToken cancellationToken);

        #endregion
    }
}
