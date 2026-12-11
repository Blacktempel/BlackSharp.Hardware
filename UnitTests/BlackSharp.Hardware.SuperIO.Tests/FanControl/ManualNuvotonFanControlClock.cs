// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Provider;

namespace BlackSharp.Hardware.SuperIO.Tests.FanControl
{
    /// <summary>
    /// Advances simulated time for fan control delays.
    /// </summary>
    internal sealed class ManualNuvotonFanControlClock : NuvotonFanControlClock
    {
        #region Fields

        /// <summary>
        /// Stores the sum of the simulated delays requested by the provider.
        /// </summary>
        private TimeSpan _elapsed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override TimeSpan Elapsed => _elapsed;

        #endregion

        #region Public

        /// <summary>
        /// Advances the clock by the requested delay.
        /// </summary>
        /// <param name="milliseconds">The nonnegative duration to add in milliseconds.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="milliseconds"/> is negative.</exception>
        public override void Sleep(int milliseconds)
        {
            if (milliseconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(milliseconds));
            }

            _elapsed += TimeSpan.FromMilliseconds(milliseconds);
        }

        #endregion
    }
}
