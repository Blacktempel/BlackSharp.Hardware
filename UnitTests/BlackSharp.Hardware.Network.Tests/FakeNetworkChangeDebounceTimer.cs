// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Monitoring;

namespace BlackSharp.Hardware.Network.Tests
{
    /// <summary>
    /// Records debounce delays and invokes the callback when the test advances the timer.
    /// </summary>
    internal sealed class FakeNetworkChangeDebounceTimer : INetworkChangeDebounceTimer
    {
        #region Properties

        /// <summary>
        /// Gets the delays requested through <see cref="Restart"/>, in milliseconds.
        /// </summary>
        public List<int> Delays { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Restart(int delayMilliseconds)
        {
            Delays.Add(delayMilliseconds);
        }

        /// <summary>
        /// Raises the elapsed event.
        /// </summary>
        public void Fire()
        {
            Elapsed?.Invoke(this, EventArgs.Empty);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler Elapsed;

        #endregion
    }
}
