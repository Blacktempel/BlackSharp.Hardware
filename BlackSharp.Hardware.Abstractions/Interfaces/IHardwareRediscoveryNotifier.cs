// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware rediscovery notifier operations.
    /// </summary>
    public interface IHardwareRediscoveryNotifier
    {
        #region Events

        /// <summary>
        /// Occurs when rediscovery requested.
        /// </summary>
        event EventHandler RediscoveryRequested;

        #endregion
    }
}
