// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware report operations.
    /// </summary>
    public interface IHardwareReportProvider
    {
        #region Public

        /// <summary>
        /// Retrieves report.
        /// </summary>
        /// <returns>The requested report.</returns>
        string GetReport();

        #endregion
    }
}
