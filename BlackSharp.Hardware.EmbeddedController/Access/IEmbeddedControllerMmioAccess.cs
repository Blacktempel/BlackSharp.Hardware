// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Defines the contract for embedded controller MMIO access operations.
    /// </summary>
    public interface IEmbeddedControllerMmioAccess
    {
        #region Public

        /// <summary>
        /// Attempts to read embedded controller MMIO value.
        /// </summary>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="registerOffset">The register offset used by the operation.</param>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadEmbeddedControllerMmioValue(
            EmbeddedControllerMmioReadKind kind,
            uint registerOffset,
            byte width,
            out ulong value);

        #endregion
    }
}
