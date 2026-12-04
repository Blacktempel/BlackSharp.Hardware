// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Mutexes;

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Provides the PSU access mutexes implementation used by the hardware monitoring system.
    /// </summary>
    internal static class PSUAccessMutexes
    {
        #region Fields

        /// <summary>
        /// Carries the Corsair link access mutex name value exchanged with the native API.
        /// </summary>
        private const string CorsairLinkAccessMutexName = "CorsairLinkReadWriteGuardMutex";

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly WorldMutex s_corsairLinkAccessMutex = new(CorsairLinkAccessMutexName);

        #endregion

        #region Public

        /// <summary>
        /// Attempts to acquire Corsair Link access.
        /// </summary>
        /// <param name="guard">Receives the acquired guard on success.</param>
        /// <returns>Whether exclusive access was acquired.</returns>
        public static bool TryAcquireCorsairLinkAccess(out IDisposable guard)
        {
            return TryAcquireCorsairLinkAccess(s_corsairLinkAccessMutex, out guard);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Acquires the supplied mutex and discards the guard if acquisition times out.
        /// </summary>
        /// <param name="mutex">The mutex to acquire.</param>
        /// <param name="guard">Receives the acquired guard, or <see langword="null"/> on failure.</param>
        /// <returns><see langword="true"/> if the mutex was acquired; otherwise, <see langword="false"/>.</returns>
        internal static bool TryAcquireCorsairLinkAccess(WorldMutex mutex, out IDisposable guard)
        {
            var candidate = new WorldMutexGuard(mutex);

            if (candidate.IsLockAcquired)
            {
                guard = candidate;

                return true;
            }

            candidate.Dispose();

            guard = null;

            return false;
        }

        #endregion
    }
}
