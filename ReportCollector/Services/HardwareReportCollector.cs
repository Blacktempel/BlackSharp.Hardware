// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text;
using ReportCollector.Models;
using UiText = ReportCollector.Resources.ReportStrings;

namespace ReportCollector.Services
{
    /// <summary>
    /// Collects a local hardware report and saves it to the selected path.
    /// </summary>
    internal sealed class HardwareReportCollector : IHardwareReportCollector
    {
        #region Constructor

        /// <summary>
        /// Creates a collector backed by the local hardware monitor.
        /// </summary>
        internal HardwareReportCollector()
            : this(new LocalSessionFactory(), TimeSpan.FromSeconds(1))
        {
        }

        /// <summary>
        /// Creates a collector with a session factory and sampling interval.
        /// </summary>
        /// <param name="sessionFactory">The factory for a single collection session.</param>
        /// <param name="refreshDelay">The interval between hardware refreshes.</param>
        internal HardwareReportCollector(IHardwareReportSessionFactory sessionFactory, TimeSpan refreshDelay)
        {
            ArgumentNullException.ThrowIfNull(sessionFactory);
            ArgumentOutOfRangeException.ThrowIfLessThan(refreshDelay, TimeSpan.Zero);

            _sessionFactory = sessionFactory;
            _refreshDelay   = refreshDelay;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the number of refreshes in a collection.
        /// </summary>
        private const int RefreshCount = 3;

        /// <summary>
        /// Encodes report text as UTF-8 with a byte-order mark.
        /// </summary>
        private static readonly UTF8Encoding s_reportEncoding = new(true);

        /// <summary>
        /// Creates the session for each report.
        /// </summary>
        private readonly IHardwareReportSessionFactory _sessionFactory;

        /// <summary>
        /// Holds the interval between hardware refreshes.
        /// </summary>
        private readonly TimeSpan _refreshDelay;

        #endregion

        #region Public

        /// <inheritdoc/>
        public Task<ReportCollectionOutcome> CollectAsync(ReportCollectionRequest request, string reportPath,
            IProgress<string> progress, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentException.ThrowIfNullOrWhiteSpace(reportPath);

            var destinationPath = Path.GetFullPath(reportPath);

            return Task.Run(() => CollectCoreAsync(request, destinationPath, progress, cancellationToken), cancellationToken);
        }

        #endregion

        #region Private

        /// <summary>
        /// Collects a report and saves collection failures to an unused report path.
        /// </summary>
        /// <param name="request">The hardware selection and reporting options.</param>
        /// <param name="destinationPath">The full path of the report file.</param>
        /// <param name="progress">The recipient of status messages, or <see langword="null"/>.</param>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>The kind of report saved to the selected path.</returns>
        private async Task<ReportCollectionOutcome> CollectCoreAsync(ReportCollectionRequest request, string destinationPath,
            IProgress<string> progress, CancellationToken cancellationToken)
        {
            string report;

            try
            {
                report = await ReadReportAsync(request, progress, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!File.Exists(destinationPath)
                 && await TryWriteFailureAsync(destinationPath, request, exception, cancellationToken).ConfigureAwait(false))
                {
                    return ReportCollectionOutcome.FailureReport;
                }

                throw;
            }

            progress?.Report(UiText.ProgressSavingReport);

            await WriteReportAsync(destinationPath, report, true, cancellationToken).ConfigureAwait(false);

            return ReportCollectionOutcome.HardwareReport;
        }

        /// <summary>
        /// Opens a session, refreshes the selected hardware and renders the report.
        /// </summary>
        /// <param name="request">The hardware selection and reporting options.</param>
        /// <param name="progress">The recipient of status messages, or <see langword="null"/>.</param>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>The report text.</returns>
        private async Task<string> ReadReportAsync(ReportCollectionRequest request, IProgress<string> progress, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var session = _sessionFactory.Create();

            progress?.Report(UiText.ProgressDetectingHardware);
            await session.OpenAsync(request, cancellationToken).ConfigureAwait(false);

            // Sample sensor readings at separate intervals.
            for (int refreshIndex = 0; refreshIndex < RefreshCount; ++refreshIndex)
            {
                cancellationToken.ThrowIfCancellationRequested();

                progress?.Report(string.Format(CultureInfo.CurrentCulture, UiText.ProgressRefreshingSensorsFormat, refreshIndex + 1, RefreshCount));
                await session.RefreshAsync(cancellationToken).ConfigureAwait(false);

                if (refreshIndex + 1 < RefreshCount)
                {
                    await Task.Delay(_refreshDelay, cancellationToken).ConfigureAwait(false);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(UiText.ProgressPreparingReport);

            return await session.GetReportAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Attempts to save failure details in a new report file.
        /// </summary>
        /// <param name="destinationPath">The full path of the report file.</param>
        /// <param name="request">The identity options for the report.</param>
        /// <param name="exception">The exception that interrupted the collection.</param>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>Whether the failure report was saved.</returns>
        private static async Task<bool> TryWriteFailureAsync(string destinationPath, ReportCollectionRequest request,
            Exception exception, CancellationToken cancellationToken)
        {
            string details = request.IncludeComputerName && request.IncludeUserName
                ? exception.ToString()
                : $"{exception.GetType().FullName} (0x{exception.HResult:X8})";

            try
            {
                await WriteReportAsync(destinationPath, $"Hardware report creation failed.{Environment.NewLine}{details}", false, cancellationToken)
                    .ConfigureAwait(false);

                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// Writes a temporary report in the destination folder and moves it into place.
        /// </summary>
        /// <param name="destinationPath">The full path of the report file.</param>
        /// <param name="report">The report text.</param>
        /// <param name="overwrite">Whether an existing file can be replaced.</param>
        /// <param name="cancellationToken">A token that signals cancellation.</param>
        /// <returns>A task that completes after the destination file is in place.</returns>
        private static async Task WriteReportAsync(string destinationPath, string report, bool overwrite, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var temporaryPath = Path.Combine(Path.GetDirectoryName(destinationPath), $".ReportCollector-{Guid.NewGuid():N}.tmp");
            bool created      = false;

            try
            {
                await using (var stream = new FileStream(
                    temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
                {
                    created = true;

                    await using var writer = new StreamWriter(stream, s_reportEncoding);
                    await writer.WriteAsync(report.AsMemory(), cancellationToken).ConfigureAwait(false);
                }

                cancellationToken.ThrowIfCancellationRequested();
                File.Move(temporaryPath, destinationPath, overwrite);

                created = false;
            }
            finally
            {
                if (created)
                {
                    TryDeleteTemporaryReport(temporaryPath);
                }
            }
        }

        /// <summary>
        /// Deletes a temporary report if the file is accessible.
        /// </summary>
        /// <param name="temporaryPath">The path of the temporary report.</param>
        private static void TryDeleteTemporaryReport(string temporaryPath)
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (IOException)
            {
                // Preserve the collection failure if the temporary report cannot be removed.
            }
            catch (UnauthorizedAccessException)
            {
                // The destination may have become inaccessible during the write.
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Creates a session that uses the local hardware monitor.
        /// </summary>
        private sealed class LocalSessionFactory : IHardwareReportSessionFactory
        {
            #region Public

            /// <inheritdoc/>
            public IHardwareReportSession Create()
            {
                return new LocalHardwareReportSession();
            }

            #endregion
        }

        #endregion
    }
}
