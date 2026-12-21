// SPDX-License-Identifier: MPL-2.0

namespace ReportCollector.Services
{
    /// <summary>
    /// Creates a new hardware session for each report.
    /// </summary>
    internal interface IHardwareReportSessionFactory
    {
        #region Public

        /// <summary>
        /// Creates a hardware report session.
        /// </summary>
        /// <returns>The unopened session.</returns>
        IHardwareReportSession Create();

        #endregion
    }
}
