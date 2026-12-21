// SPDX-License-Identifier: MPL-2.0

using System.Text;
using ReportCollector.Models;
using ReportCollector.Services;

namespace ReportCollector.Tests
{
    /// <summary>
    /// Verifies collection and report output using synthetic hardware sessions.
    /// </summary>
    [TestClass]
    public sealed class HardwareReportCollectorTests
    {
        #region Public

        /// <summary>
        /// Saves the synthetic report after three refreshes and session disposal.
        /// </summary>
        [TestMethod]
        public async Task ReportUsesSelectedHardwareAndReplacesThePreviousFile()
        {
            // Arrange
            const string Report = "Sample: 42 °C";

            var request = new ReportCollectionRequest(ReportHardwareCategories.Memory | ReportHardwareCategories.GPU, false, false);
            var session = new ReportSession { Report = Report };

            var collector = new HardwareReportCollector(session, TimeSpan.Zero);

            var directory = Directory.CreateTempSubdirectory("ReportCollector-");
            var path      = Path.Combine(directory.FullName, "HardwareReport.txt");

            try
            {
                await File.WriteAllTextAsync(path, "Previous report");

                // Act
                var outcome = await collector.CollectAsync(request, path, null, CancellationToken.None);

                // Assert
                Assert.AreEqual(ReportCollectionOutcome.HardwareReport, outcome);
                Assert.AreSame(request, session.Request);

                CollectionAssert.AreEqual(new[] { "Open", "Refresh", "Refresh", "Refresh", "Report", "Dispose" }, session.Calls);

                Assert.AreEqual(Report, await File.ReadAllTextAsync(path, Encoding.UTF8));

                CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, (await File.ReadAllBytesAsync(path)).Take(3).ToArray());
                CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(directory.FullName));
            }
            finally
            {
                directory.Delete(true);
            }
        }

        /// <summary>
        /// Keeps the previous report when refreshing the hardware session fails.
        /// </summary>
        [TestMethod]
        public async Task CollectionFailureDoesNotReplaceThePreviousFile()
        {
            // Arrange
            const string ExistingReport = "Previous report";

            var request   = new ReportCollectionRequest(ReportHardwareCategories.Storage, false, false);
            var failure   = new IOException("Synthetic refresh failure.");

            var session   = new ReportSession { RefreshFailure = failure };
            var collector = new HardwareReportCollector(session, TimeSpan.Zero);

            var directory = Directory.CreateTempSubdirectory("ReportCollector-");
            var path      = Path.Combine(directory.FullName, "HardwareReport.txt");

            try
            {
                await File.WriteAllTextAsync(path, ExistingReport);

                // Act
                var result = await Assert.ThrowsExactlyAsync<IOException>(
                    () => collector.CollectAsync(request, path, null, CancellationToken.None));

                // Assert
                Assert.AreSame(failure, result);

                Assert.AreEqual(ExistingReport, await File.ReadAllTextAsync(path));

                CollectionAssert.AreEqual(new[] { "Open", "Refresh", "Dispose" }, session.Calls);
            }
            finally
            {
                directory.Delete(true);
            }
        }

        /// <summary>
        /// Saves exception text when both report identity options are enabled.
        /// </summary>
        /// <param name="includeComputerName">Whether the report may include the computer name.</param>
        /// <param name="includeUserName">Whether the report may include the user name.</param>
        [TestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(false, true)]
        [DataRow(true, true)]
        public async Task FailureReportRespectsIdentityOptions(bool includeComputerName, bool includeUserName)
        {
            // Arrange
            const string FailureMessage = "Synthetic account and computer in diagnostic text.";

            var request   = new ReportCollectionRequest(ReportHardwareCategories.Storage, includeComputerName, includeUserName);
            var session   = new ReportSession { RefreshFailure = new IOException(FailureMessage) };
            var collector = new HardwareReportCollector(session, TimeSpan.Zero);

            var directory = Directory.CreateTempSubdirectory("ReportCollector-");
            var path      = Path.Combine(directory.FullName, "HardwareReport.txt");

            try
            {
                // Act
                var outcome = await collector.CollectAsync(request, path, null, CancellationToken.None);

                // Assert
                var report = await File.ReadAllTextAsync(path);

                Assert.AreEqual(ReportCollectionOutcome.FailureReport, outcome);

                StringAssert.Contains(report, typeof(IOException).FullName);

                Assert.AreEqual(includeComputerName && includeUserName, report.Contains(FailureMessage, StringComparison.Ordinal));
            }
            finally
            {
                directory.Delete(true);
            }
        }

        /// <summary>
        /// Stops after the first refresh when canceled and preserves the previous report.
        /// </summary>
        [TestMethod]
        public async Task CancellationDisposesTheSessionAndPreservesThePreviousFile()
        {
            // Arrange
            const string ExistingReport = "Previous report";

            using var cancellationSource = new CancellationTokenSource();

            var request   = new ReportCollectionRequest(ReportHardwareCategories.Storage, false, false);
            var session   = new ReportSession { CancelOnRefresh = cancellationSource };
            var collector = new HardwareReportCollector(session, TimeSpan.Zero);

            var directory = Directory.CreateTempSubdirectory("ReportCollector-");
            var path      = Path.Combine(directory.FullName, "HardwareReport.txt");

            try
            {
                await File.WriteAllTextAsync(path, ExistingReport);

                // Act
                await Assert.ThrowsAsync<OperationCanceledException>(
                    () => collector.CollectAsync(request, path, null, cancellationSource.Token));

                // Assert
                CollectionAssert.AreEqual(new[] { "Open", "Refresh", "Dispose" }, session.Calls);

                Assert.AreEqual(ExistingReport, await File.ReadAllTextAsync(path));
            }
            finally
            {
                directory.Delete(true);
            }
        }

        /// <summary>
        /// Enables each extra diagnostic section for its hardware categories.
        /// </summary>
        /// <param name="category">The selected category mask.</param>
        /// <param name="includeSMBIOS">Whether firmware diagnostics are included.</param>
        /// <param name="includeSMBus">Whether bus diagnostics are included.</param>
        [TestMethod]
        [DataRow((int)ReportHardwareCategories.Storage , false, false)]
        [DataRow((int)ReportHardwareCategories.Firmware, true , false)]
        [DataRow((int)ReportHardwareCategories.Memory  , false, true )]
        [DataRow((int)ReportHardwareCategories.SuperIO , false, true )]
        [DataRow((int)ReportHardwareCategories.All     , true , true )]
        public void ReportOptionsSelectOnlyRelevantDiagnosticSections(int category, bool includeSMBIOS, bool includeSMBus)
        {
            // Arrange
            var request = new ReportCollectionRequest((ReportHardwareCategories)category, true, false);

            // Act
            var options = LocalHardwareReportSession.CreateReportOptions(request);

            // Assert
            Assert.AreEqual(includeSMBIOS, options.IncludeSMBIOSData);
            Assert.AreEqual(includeSMBus, options.IncludeSMBusDiagnostics);

            Assert.IsTrue(options.IncludeComputerName);
            Assert.IsFalse(options.IncludeUserName);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies a synthetic report and records the collection operations.
        /// </summary>
        private sealed class ReportSession : IHardwareReportSession, IHardwareReportSessionFactory
        {
            #region Properties

            /// <summary>
            /// Gets the collection operations in call order.
            /// </summary>
            internal List<string> Calls { get; } = new();

            /// <summary>
            /// Gets the request passed to the session.
            /// </summary>
            internal ReportCollectionRequest Request { get; private set; }

            /// <summary>
            /// Gets or sets the synthetic report text.
            /// </summary>
            internal string Report { get; init; }

            /// <summary>
            /// Gets or sets the exception to return from a refresh.
            /// </summary>
            internal Exception RefreshFailure { get; init; }

            /// <summary>
            /// Gets or sets the cancellation source to cancel during refresh.
            /// </summary>
            internal CancellationTokenSource CancelOnRefresh { get; init; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IHardwareReportSession Create()
            {
                return this;
            }

            /// <inheritdoc/>
            public Task OpenAsync(ReportCollectionRequest request, CancellationToken cancellationToken)
            {
                Calls.Add("Open");
                Request = request;

                return Task.CompletedTask;
            }

            /// <inheritdoc/>
            public Task RefreshAsync(CancellationToken cancellationToken)
            {
                Calls.Add("Refresh");
                CancelOnRefresh?.Cancel();

                return RefreshFailure == null ? Task.CompletedTask : Task.FromException(RefreshFailure);
            }

            /// <inheritdoc/>
            public Task<string> GetReportAsync(CancellationToken cancellationToken)
            {
                Calls.Add("Report");

                return Task.FromResult(Report);
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                Calls.Add("Dispose");
            }

            #endregion
        }

        #endregion
    }
}
