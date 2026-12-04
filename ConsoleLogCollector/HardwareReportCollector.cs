// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text;

namespace ConsoleLogCollector
{
    /// <summary>
    /// Collects a diagnostic hardware report and preserves failures.
    /// </summary>
    internal static class HardwareReportCollector
    {
        #region Constants

        /// <summary>
        /// The number of refreshes to perform.
        /// </summary>
        private const int Refreshes = 3;

        #endregion

        #region Internal

        /// <summary>
        /// Discovers local hardware and writes the report beside the executable.
        /// </summary>
        internal static void Run()
        {
            // Use a consistent culture for the report and for background provider work.
            SetReportCulture();

            Console.OutputEncoding = Encoding.UTF8;

            Collect(new LocalHardwareReportSession(), HardwareReportOutput.DefaultReportPath, Console.Out, TimeSpan.FromSeconds(1));
        }

        /// <summary>
        /// Collects a report from the session and saves any collection or output failure.
        /// </summary>
        /// <param name="session">The session to open, refresh, and dispose.</param>
        /// <param name="reportPath">The destination file to create or replace.</param>
        /// <param name="output">The writer for progress messages.</param>
        /// <param name="refreshDelay">The pause after each refresh.</param>
        internal static void Collect(IHardwareReportSession session, string reportPath, TextWriter output, TimeSpan refreshDelay)
        {
            try
            {
                using (session)
                {
                    output.WriteLine("Collecting hardware data. This can take a moment...");
                    output.WriteLine();
                    output.WriteLine("Creating hardware monitor...");

                    session.Open();

                    // Run each refresh step, reporting its ordinal and pausing for the configured interval.
                    for (int refreshNumber = 0; refreshNumber < Refreshes; ++refreshNumber)
                    {
                        output.WriteLine($"Performing refresh {refreshNumber + 1} of {Refreshes}...");
                        session.Refresh();

                        Thread.Sleep(refreshDelay);
                    }

                    output.WriteLine("Collecting report...");

                    HardwareReportOutput.WriteSuccess(reportPath, output, session.GetReport());
                }
            }
            catch (Exception exception)
            {
                HardwareReportOutput.WriteFailure(reportPath, output, exception);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Selects English (United States) for the diagnostic process.
        /// </summary>
        private static void SetReportCulture()
        {
            var reportCulture = CultureInfo.GetCultureInfo("en-US");

            CultureInfo.CurrentCulture                = reportCulture;
            CultureInfo.CurrentUICulture              = reportCulture;
            CultureInfo.DefaultThreadCurrentCulture   = reportCulture;
            CultureInfo.DefaultThreadCurrentUICulture = reportCulture;
        }

        #endregion
    }
}
