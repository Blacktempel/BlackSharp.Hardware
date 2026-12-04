// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware operations.
    /// </summary>
    public interface IHardwareProvider
    {
        #region Public

        /// <summary>
        /// Discovers hardware.
        /// </summary>
        /// <returns>The discover hardware entries.</returns>
        IReadOnlyList<IHardware> DiscoverHardware();

        #endregion
    }
}
