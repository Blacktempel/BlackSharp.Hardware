// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware refresh status operations.
    /// </summary>
    public interface IHardwareRefreshStatus
    {
        #region Properties

        /// <summary>
        /// Gets the last refresh succeeded.
        /// </summary>
        bool LastRefreshSucceeded { get; }

        #endregion
    }
}
