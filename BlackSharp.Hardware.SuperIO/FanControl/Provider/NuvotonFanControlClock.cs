// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;

namespace BlackSharp.Hardware.SuperIO.FanControl.Provider
{
    /// <summary>
    /// Supplies time and delays for Nuvoton fan controller commands.
    /// </summary>
    internal class NuvotonFanControlClock
    {
        #region Fields

        /// <summary>
        /// Measures elapsed time from a shared origin.
        /// </summary>
        private static readonly Stopwatch s_stopwatch = Stopwatch.StartNew();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the time elapsed since the clock's origin.
        /// </summary>
        public virtual TimeSpan Elapsed => s_stopwatch.Elapsed;

        #endregion

        #region Public

        /// <summary>
        /// Suspends the current thread for the specified interval.
        /// </summary>
        /// <param name="milliseconds">The time to wait in milliseconds. Use -1 to wait indefinitely.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="milliseconds"/> is less than -1.</exception>
        public virtual void Sleep(int milliseconds)
        {
            Thread.Sleep(milliseconds);
        }

        #endregion
    }
}
