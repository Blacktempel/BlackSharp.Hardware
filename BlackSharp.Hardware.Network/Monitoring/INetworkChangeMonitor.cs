// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Monitoring
{
    /// <summary>
    /// Defines the contract for network change operations.
    /// </summary>
    public interface INetworkChangeMonitor : IDisposable
    {
        #region Events

        /// <summary>
        /// Occurs when network changed.
        /// </summary>
        event EventHandler NetworkChanged;

        #endregion
    }
}
