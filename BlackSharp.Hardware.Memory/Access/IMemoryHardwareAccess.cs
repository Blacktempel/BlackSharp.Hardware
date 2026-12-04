// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Supplies the independently optional hardware capabilities used by the memory subsystem.
    /// </summary>
    public interface IMemoryHardwareAccess
    {
        #region Properties

        /// <summary>
        /// Gets the SMBus transport, or <see langword="null"/> when SMBus access is unavailable.
        /// </summary>
        IMemorySMBusTransport SMBus { get; }

        #endregion

        #region Public

        /// <summary>
        /// Attempts to obtain memory-controller access.
        /// </summary>
        /// <param name="access">When this method returns, contains the memory-controller access implementation.</param>
        /// <returns>
        /// <see langword="true"/> when memory-controller access is available; otherwise, <see langword="false"/>.
        /// </returns>
        bool TryGetMemoryControllerAccess(out IMemoryControllerAccess access);

        #endregion
    }
}
