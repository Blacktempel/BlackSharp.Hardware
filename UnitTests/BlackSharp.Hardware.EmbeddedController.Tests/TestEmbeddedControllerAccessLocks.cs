// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Access;

namespace BlackSharp.Hardware.EmbeddedController.Tests
{
    /// <summary>
    /// Supplies configurable access results for simulated embedded-controller operations.
    /// </summary>
    internal sealed class TestEmbeddedControllerAccessLocks : IEmbeddedControllerAccessLocks
    {
        #region Properties

        /// <summary>
        /// Gets or sets whether EC access is granted.
        /// </summary>
        public bool EmbeddedControllerAvailable { get; set; } = true;

        /// <summary>
        /// Gets or sets whether ISA bus access is granted.
        /// </summary>
        public bool IsaBusAvailable { get; set; } = true;

        /// <summary>
        /// Gets or sets the EC scope returned when access is granted.
        /// </summary>
        public IDisposable EmbeddedControllerGuard { get; set; }

        /// <summary>
        /// Gets the number of ISA bus access requests.
        /// </summary>
        public int IsaBusAttempts { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryAcquireEmbeddedControllerAccess(out IDisposable guard)
        {
            guard = EmbeddedControllerAvailable ? EmbeddedControllerGuard : null;

            return EmbeddedControllerAvailable;
        }

        /// <inheritdoc/>
        public bool TryAcquireIsaBusAccess(out IDisposable guard)
        {
            ++IsaBusAttempts;

            guard = null;

            return IsaBusAvailable;
        }

        #endregion
    }
}
