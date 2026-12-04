// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for fan control refreshable hardware operations.
    /// </summary>
    public interface IFanControlRefreshableHardware
    {
        #region Public

        /// <summary>
        /// Refreshes fan controls.
        /// </summary>
        void RefreshFanControls();

        #endregion
    }
}
