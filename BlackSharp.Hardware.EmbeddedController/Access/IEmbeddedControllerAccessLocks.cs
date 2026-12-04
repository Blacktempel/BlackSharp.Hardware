// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Provides the access guards for embedded-controller and ISA bus operations.
    /// </summary>
    internal interface IEmbeddedControllerAccessLocks
    {
        #region Public

        /// <summary>
        /// Attempts to acquire the embedded-controller lock.
        /// </summary>
        /// <param name="guard">Receives the release scope, if any.</param>
        /// <returns><see langword="true"/> when access is granted; otherwise, <see langword="false"/>.</returns>
        bool TryAcquireEmbeddedControllerAccess(out IDisposable guard);

        /// <summary>
        /// Attempts to acquire the ISA bus lock.
        /// </summary>
        /// <param name="guard">Receives the release scope, if any.</param>
        /// <returns><see langword="true"/> when access is granted; otherwise, <see langword="false"/>.</returns>
        bool TryAcquireIsaBusAccess(out IDisposable guard);

        #endregion
    }
}
