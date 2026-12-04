// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware performance diagnostic operations.
    /// </summary>
    public interface IHardwarePerformanceDiagnosticProvider
    {
        #region Public

        /// <summary>
        /// Retrieves performance measurements.
        /// </summary>
        /// <returns>The requested performance measurements entries.</returns>
        IReadOnlyList<HardwarePerformanceMeasurement> GetPerformanceMeasurements();

        #endregion
    }
}
