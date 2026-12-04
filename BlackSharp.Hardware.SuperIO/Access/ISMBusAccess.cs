// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;

namespace BlackSharp.Hardware.SuperIO.Access
{
    /// <summary>
    /// Defines the contract for SMBus access operations.
    /// </summary>
    public interface ISMBusAccess
    {
        #region Public

        /// <summary>
        /// Attempts to retrieve SMBus controllers.
        /// </summary>
        /// <param name="controllers">Receives the controllers on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether the controllers were retrieved.</returns>
        bool TryGetSMBusControllers(out IReadOnlyList<SMBusIdentificationResult> controllers, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read byte.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadByte(uint controllerIndex, byte address, byte command, out byte value, out DriverIoctlFailure? failure);

        #endregion
    }
}
