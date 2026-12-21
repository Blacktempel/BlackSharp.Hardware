// SPDX-License-Identifier: MPL-2.0

namespace ReportCollector.Services
{
    /// <summary>
    /// Selects a local destination for the hardware report.
    /// </summary>
    internal interface IReportFilePicker
    {
        #region Public

        /// <summary>
        /// Prompts for the local report path.
        /// </summary>
        /// <returns>The chosen path, or <see langword="null"/> if the dialog was dismissed.</returns>
        Task<string> PickReportPathAsync();

        #endregion
    }
}
