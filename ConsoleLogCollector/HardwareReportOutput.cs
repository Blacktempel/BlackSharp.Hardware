// SPDX-License-Identifier: MPL-2.0

using System.Text;

namespace ConsoleLogCollector
{
    /// <summary>
    /// Writes diagnostic reports to disk.
    /// </summary>
    internal static class HardwareReportOutput
    {
        #region Properties

        /// <summary>
        /// Gets the default report path beside the executable.
        /// </summary>
        internal static string DefaultReportPath => Path.Combine(AppContext.BaseDirectory, "HardwareReport.txt");

        #endregion

        #region Internal

        /// <summary>
        /// Writes the report.
        /// </summary>
        /// <param name="reportPath">The destination file to create or replace.</param>
        /// <param name="output">The writer for status messages.</param>
        /// <param name="report">The diagnostic report text.</param>
        internal static void WriteSuccess(string reportPath, TextWriter output, string report)
        {
            WriteReport(reportPath, report);

            output.WriteLine("Hardware report written to:");
            output.WriteLine(reportPath);
        }

        /// <summary>
        /// Saves the complete exception to the report or prints both failures if output fails.
        /// </summary>
        /// <param name="reportPath">The destination file for the error report.</param>
        /// <param name="output">The writer for status messages.</param>
        /// <param name="exception">The failure that prevented report collection or output.</param>
        internal static void WriteFailure(string reportPath, TextWriter output, Exception exception)
        {
            var errorReport = "Hardware report creation failed:" + Environment.NewLine + exception;

            try
            {
                WriteReport(reportPath, errorReport);

                output.WriteLine("Hardware report creation failed. Error details were written to:");
                output.WriteLine(reportPath);
            }
            catch (Exception writeException)
            {
                output.WriteLine("Hardware report creation and report file output failed:");
                output.WriteLine(exception.Message);
                output.WriteLine(writeException.Message);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Writes the supplied text as UTF-8 with a byte-order mark.
        /// </summary>
        /// <param name="reportPath">The destination file to create or replace.</param>
        /// <param name="report">The text to write.</param>
        private static void WriteReport(string reportPath, string report)
        {
            File.WriteAllText(reportPath, report, new UTF8Encoding(true));
        }

        #endregion
    }
}
