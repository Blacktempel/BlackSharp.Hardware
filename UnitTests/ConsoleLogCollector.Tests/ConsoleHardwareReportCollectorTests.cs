// SPDX-License-Identifier: MPL-2.0

namespace ConsoleLogCollector.Tests
{
    /// <summary>
    /// Verifies the collector workflow using a fixed report session.
    /// </summary>
    [TestClass]
    public sealed class ConsoleHardwareReportCollectorTests
    {
        #region Public

        /// <summary>
        /// Opens the session, refreshes it three times, writes its report and disposes it.
        /// </summary>
        [TestMethod]
        public void CollectorRefreshesThenWritesTheReport()
        {
            // Arrange
            var session      = new ConsoleHardwareReportSessionFixture { Report = "Synthetic diagnostic report" };
            var reportPath   = Path.Combine(Path.GetTempPath(), "blacksharp-report-" + Guid.NewGuid().ToString("N") + ".txt");
            using var status = new StringWriter();

            try
            {
                // Act
                HardwareReportCollector.Collect(session, reportPath, status, TimeSpan.Zero);

                // Assert
                CollectionAssert.AreEqual(
                    new[]
                    {
                        nameof(IHardwareReportSession.Open),
                        nameof(IHardwareReportSession.Refresh),
                        nameof(IHardwareReportSession.Refresh),
                        nameof(IHardwareReportSession.Refresh),
                        nameof(IHardwareReportSession.GetReport),
                        nameof(IDisposable.Dispose),
                    },
                    session.Calls);
                Assert.AreEqual(session.Report, File.ReadAllText(reportPath));
                CollectionAssert.AreEqual(
                    new[]
                    {
                        "Collecting hardware data. This can take a moment...",
                        string.Empty,
                        "Creating hardware monitor...",
                        "Performing refresh 1 of 3...",
                        "Performing refresh 2 of 3...",
                        "Performing refresh 3 of 3...",
                        "Collecting report...",
                        "Hardware report written to:",
                        reportPath,
                        string.Empty,
                    },
                    status.ToString().Split(new[] { status.NewLine }, StringSplitOptions.None));
            }
            finally
            {
                File.Delete(reportPath);
            }
        }

        /// <summary>
        /// Records a session failure in the report and disposes the session.
        /// </summary>
        /// <param name="failingOperation">The session operation that throws.</param>
        /// <param name="refreshCalls">The expected number of refresh calls.</param>
        /// <param name="reportCalls">The expected number of report requests.</param>
        [TestMethod]
        [DataRow(nameof(IHardwareReportSession.Open), 0, 0)]
        [DataRow(nameof(IHardwareReportSession.Refresh), 1, 0)]
        [DataRow(nameof(IHardwareReportSession.GetReport), 3, 1)]
        [DataRow(nameof(IDisposable.Dispose), 3, 1)]
        public void SessionFailuresProduceAnErrorReport(string failingOperation, int refreshCalls, int reportCalls)
        {
            // Arrange
            var session = new ConsoleHardwareReportSessionFixture
            {
                FailingOperation = failingOperation,
                Report           = "Synthetic diagnostic report"
            };
            var reportPath   = Path.Combine(Path.GetTempPath(), "blacksharp-report-" + Guid.NewGuid().ToString("N") + ".txt");
            using var status = new StringWriter();

            try
            {
                // Act
                HardwareReportCollector.Collect(session, reportPath, status, TimeSpan.Zero);

                // Assert
                Assert.AreEqual(nameof(IHardwareReportSession.Open), session.Calls.First());
                Assert.AreEqual(nameof(IDisposable.Dispose), session.Calls.Last());
                Assert.AreEqual(refreshCalls, session.Calls.Count(operation => operation == nameof(IHardwareReportSession.Refresh)));
                Assert.AreEqual(reportCalls, session.Calls.Count(operation => operation == nameof(IHardwareReportSession.GetReport)));

                var report = File.ReadAllText(reportPath);

                StringAssert.StartsWith(report, "Hardware report creation failed:");
                StringAssert.Contains(report, $"Synthetic {failingOperation} failure.");
                StringAssert.Contains(status.ToString(), "Error details were written to:" + status.NewLine + reportPath);
            }
            finally
            {
                File.Delete(reportPath);
            }
        }

        #endregion
    }
}
