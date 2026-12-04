// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Synchronization;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Uses the driver's shared mutexes for embedded-controller and ISA bus access.
    /// </summary>
    internal sealed class DriverEmbeddedControllerAccessLocks : IEmbeddedControllerAccessLocks
    {
        #region Constructor

        /// <summary>
        /// Initializes the shared driver lock provider.
        /// </summary>
        private DriverEmbeddedControllerAccessLocks()
        {
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the shared driver lock provider.
        /// </summary>
        internal static DriverEmbeddedControllerAccessLocks Instance { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryAcquireEmbeddedControllerAccess(out IDisposable guard)
        {
            return DriverHardwareAccessMutexes.TryAcquireEmbeddedControllerAccess(out guard);
        }

        /// <inheritdoc/>
        public bool TryAcquireIsaBusAccess(out IDisposable guard)
        {
            return DriverHardwareAccessMutexes.TryAcquireHardwareAccess(DriverHardwareAccessSpace.IoPort, out guard);
        }

        #endregion
    }
}
