// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Defines the contract for ACPI embedded controller external access operations.
    /// </summary>
    public interface IAcpiEmbeddedControllerExternalAccess
    {
        #region Public

        /// <summary>
        /// Attempts to read embedded controller byte.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="profileID">The profile ID used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            out byte value);

        /// <summary>
        /// Attempts to write embedded controller byte.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="profileID">The profile ID used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="accessKind">The access kind used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryWriteEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            byte value);

        #endregion
    }
}
