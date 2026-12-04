// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware batch refresh operations.
    /// </summary>
    public interface IHardwareBatchRefreshProvider
    {
        #region Public

        /// <summary>
        /// Refreshes hardware.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        void RefreshHardware(IReadOnlyList<IHardware> hardware);

        #endregion
    }
}
