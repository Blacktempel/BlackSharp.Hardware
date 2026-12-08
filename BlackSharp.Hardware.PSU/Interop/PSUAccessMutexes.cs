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

        #region Internal

        /// <summary>
        /// Attempts to acquire Corsair Link access.
        /// </summary>
        /// <param name="mutex">The mutex to acquire, or <see langword="null"/> to acquire the shared Corsair Link mutex.</param>
        /// <param name="guard">Receives the acquired guard, or <see langword="null"/> on failure.</param>
        /// <param name="timeoutMilliseconds">The wait limit in milliseconds, or <see langword="null"/> to use the mutex default.</param>
        /// <returns><see langword="true"/> if the mutex was acquired; otherwise, <see langword="false"/>.</returns>
        internal static bool TryAcquireCorsairLinkAccess(WorldMutex mutex, out IDisposable guard, uint? timeoutMilliseconds = null)
        {
            var candidate = new CorsairLinkAccessGuard(mutex ?? s_corsairLinkAccessMutex, timeoutMilliseconds);

            if (candidate.IsLockAcquired)
            {
                guard = candidate;

                return true;
            }

            guard = null;

            return false;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Manages one acquisition of the Corsair Link mutex.
        /// </summary>
        /// <remarks>
        /// Dispose the guard on the thread that acquired the mutex.
        /// </remarks>
        private sealed class CorsairLinkAccessGuard : IDisposable
        {
            #region Constructor

            /// <summary>
            /// Attempts to acquire the supplied mutex.
            /// </summary>
            /// <param name="mutex">The mutex to acquire.</param>
            /// <param name="timeoutMilliseconds">The wait limit in milliseconds, or <see langword="null"/> to use the mutex default.</param>
            public CorsairLinkAccessGuard(WorldMutex mutex, uint? timeoutMilliseconds)
            {
                var acquired = timeoutMilliseconds.HasValue ? mutex.Lock(timeoutMilliseconds.Value) : mutex.Lock();

                if (acquired)
                {
                    _mutex = mutex;
                }
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the mutex until its acquisition is released.
            /// </summary>
            private WorldMutex _mutex;

            #endregion

            #region Properties

            /// <summary>
            /// Gets whether the guard owns the mutex.
            /// </summary>
            public bool IsLockAcquired => _mutex != null;

            #endregion

            #region Public

            /// <summary>
            /// Releases the acquired mutex once.
            /// </summary>
            public void Dispose()
            {
                var mutex = _mutex;
                _mutex    = null;

                mutex?.Unlock();
            }

            #endregion
        }

        #endregion
    }
}
