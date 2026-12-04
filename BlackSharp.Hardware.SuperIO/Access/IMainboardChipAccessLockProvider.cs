// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.Access
{
    /// <summary>
    /// Defines the contract for mainboard chip access lock operations.
    /// </summary>
    internal interface IMainboardChipAccessLockProvider
    {
        #region Public

        /// <summary>
        /// Processes acquire isa bus access for the mainboard chip access lock component.
        /// </summary>
        /// <returns>The value produced by acquire isa bus access.</returns>
        IDisposable AcquireIsaBusAccess();

        #endregion
    }
}
