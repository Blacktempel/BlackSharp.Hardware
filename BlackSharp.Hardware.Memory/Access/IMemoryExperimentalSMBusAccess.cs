// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Optionally enables unknown SMBus controllers on transports that support explicit activation.
    /// </summary>
    public interface IMemoryExperimentalSMBusAccess
    {
        /// <summary>
        /// Attempts to activate experimental controllers before memory module discovery.
        /// </summary>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether activation succeeded.</returns>
        bool TryActivateExperimentalControllers(out DriverIoctlFailure? failure);
    }
}
