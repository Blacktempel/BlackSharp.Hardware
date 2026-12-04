// SPDX-License-Identifier: MPL-2.0

using System.Text;

namespace ConsoleLogCollector.Tests
{
    /// <summary>
    /// Verifies diagnostic report encoding and status messages using synthetic text.
    /// </summary>
    [TestClass]
    public sealed class ConsoleHardwareReportOutputTests
    {
        #region Public

        /// <summary>
        /// Resolves the default report path beside the executable.
        /// </summary>
        [TestMethod]
        public void DefaultReportPathDoesNotDependOnTheWorkingDirectory()
        {
            // Arrange
            var executableDirectory = AppContext.BaseDirectory;

            // Act
            var path = HardwareReportOutput.DefaultReportPath;

            // Assert
            Assert.AreEqual(Path.Combine(executableDirectory, "HardwareReport.txt"), path);
        }

        /// <summary>
        /// Replaces a previous report with UTF-8 text, then announces the destination.
        /// </summary>
        [TestMethod]
        public void SuccessfulReportPreservesUnicodeAndPrintsItsDestination()
        {
            // Arrange
            const string Report = "Beispiel: Frühprüfung – 温度";
            var reportPath      = Path.Combine(Path.GetTempPath(), "blacksharp-report-" + Guid.NewGuid().ToString("N") + ".txt");
            using var status    = new StringWriter();

            try
            {
                File.WriteAllText(reportPath, "Previous report");

                // Act
                HardwareReportOutput.WriteSuccess(reportPath, status, Report);

                // Assert
                Assert.AreEqual(Report, File.ReadAllText(reportPath, Encoding.UTF8));
                CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(reportPath).Take(3).ToArray());
                Assert.AreEqual("Hardware report written to:" + status.NewLine + reportPath + status.NewLine, status.ToString());
            }
            finally
            {
                File.Delete(reportPath);
            }
        }

        /// <summary>
        /// Replaces a stale report with the original exception, including its cause and stack.
        /// </summary>
        [TestMethod]
        public void CollectionFailureReplacesThePreviousReportWithFullExceptionDetails()
        {
            // Arrange
            var reportPath   = Path.Combine(Path.GetTempPath(), "blacksharp-report-" + Guid.NewGuid().ToString("N") + ".txt");
            using var status = new StringWriter();
            InvalidOperationException failure;

            try
            {
                throw new InvalidOperationException("Collector failed: Überprüfung", new IOException("Synthetic cause"));
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            try
            {
                File.WriteAllText(reportPath, "Previous report");

                // Act
                HardwareReportOutput.WriteFailure(reportPath, status, failure);

                // Assert
                var text = File.ReadAllText(reportPath, Encoding.UTF8);

                Assert.AreEqual("Hardware report creation failed:" + Environment.NewLine + failure, text);
                StringAssert.Contains(text, "Collector failed: Überprüfung");
                StringAssert.Contains(text, "Synthetic cause");
                StringAssert.Contains(text, nameof(CollectionFailureReplacesThePreviousReportWithFullExceptionDetails));
                CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(reportPath).Take(3).ToArray());
                Assert.AreEqual("Hardware report creation failed. Error details were written to:" + status.NewLine + reportPath + status.NewLine,
                    status.ToString());
            }
            finally
            {
                File.Delete(reportPath);
            }
        }

        /// <summary>
        /// Prints both errors when the destination directory is missing.
        /// </summary>
        [TestMethod]
        public void UnwritableFailureReportShowsCollectionAndWriteErrors()
        {
            // Arrange
            var directory    = Path.Combine(Path.GetTempPath(), "blacksharp-report-" + Guid.NewGuid().ToString("N"));
            var reportPath   = Path.Combine(directory, "HardwareReport.txt");
            using var status = new StringWriter();
            var failure      = new InvalidOperationException("Synthetic collection error");

            // Act
            HardwareReportOutput.WriteFailure(reportPath, status, failure);

            // Assert
            Assert.IsFalse(File.Exists(reportPath));

            var lines = status.ToString().Split(new[] { status.NewLine }, StringSplitOptions.None);

            Assert.HasCount(4, lines);
            Assert.AreEqual("Hardware report creation and report file output failed:", lines[0]);
            Assert.AreEqual(failure.Message, lines[1]);
            StringAssert.Contains(lines[2], reportPath);
            Assert.AreEqual(string.Empty, lines[3]);
        }

        /// <summary>
        /// Leaves progress output empty if the report was not written.
        /// </summary>
        [TestMethod]
        public void UnwritableReportDoesNotAnnounceSuccess()
        {
            // Arrange
            var directory    = Path.Combine(Path.GetTempPath(), "blacksharp-report-" + Guid.NewGuid().ToString("N"));
            var reportPath   = Path.Combine(directory, "HardwareReport.txt");
            using var status = new StringWriter();

            // Act and assert
            Assert.ThrowsExactly<DirectoryNotFoundException>(() => HardwareReportOutput.WriteSuccess(reportPath, status, "Synthetic data"));
            Assert.AreEqual(string.Empty, status.ToString());
        }

        #endregion
    }
}
