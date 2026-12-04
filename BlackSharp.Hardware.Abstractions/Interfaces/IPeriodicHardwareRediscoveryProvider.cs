// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for periodic hardware rediscovery operations.
    /// </summary>
    public interface IPeriodicHardwareRediscoveryProvider : IHardwareProvider
    {
        #region Public

        /// <summary>
        /// Processes rediscover hardware for the periodic hardware rediscovery component.
        /// </summary>
        /// <returns>The rediscover hardware entries.</returns>
        IReadOnlyList<IHardware> RediscoverHardware();

        #endregion
    }
}
