// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Monitoring
{
    /// <summary>
    /// Signals an elapsed debounce delay on the thread pool.
    /// </summary>
    internal sealed class NetworkChangeDebounceTimer : INetworkChangeDebounceTimer
    {
        #region Constructor

        /// <summary>
        /// Creates an inactive network debounce timer.
        /// </summary>
        public NetworkChangeDebounceTimer()
        {
            _timer = new Timer(_ => Elapsed?.Invoke(this, EventArgs.Empty), null, Timeout.Infinite, Timeout.Infinite);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Holds the one-shot timer that invokes the rediscovery callback.
        /// </summary>
        private readonly Timer _timer;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Restart(int delayMilliseconds)
        {
            _timer.Change(delayMilliseconds, Timeout.Infinite);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _timer.Dispose();
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler Elapsed;

        #endregion
    }
}
