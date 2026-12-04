// SPDX-License-Identifier: MPL-2.0

namespace ConsoleLogCollector
{
    /// <summary>
    /// Provides the device session for one diagnostic report.
    /// </summary>
    internal interface IHardwareReportSession : IDisposable
    {
        #region Public

        /// <summary>
        /// Opens the session for collection.
        /// </summary>
        void Open();

        /// <summary>
        /// Refreshes the session's current hardware snapshot.
        /// </summary>
        void Refresh();

        /// <summary>
        /// Formats the current snapshot.
        /// </summary>
        /// <returns>The diagnostic report.</returns>
        string GetReport();

        #endregion
    }
}
