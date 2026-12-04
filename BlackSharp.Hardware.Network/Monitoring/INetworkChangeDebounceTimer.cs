// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Monitoring
{
    /// <summary>
    /// Schedules a single signal for a burst of network change notifications.
    /// </summary>
    internal interface INetworkChangeDebounceTimer : IDisposable
    {
        #region Public

        /// <summary>
        /// Sets the delay for the next callback, replacing the pending delay.
        /// </summary>
        /// <param name="delayMilliseconds">The delay in milliseconds.</param>
        void Restart(int delayMilliseconds);

        #endregion

        #region Events

        /// <summary>
        /// Occurs when the pending debounce delay elapses.
        /// </summary>
        event EventHandler Elapsed;

        #endregion
    }
}
