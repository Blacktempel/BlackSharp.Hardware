// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Models;

namespace BlackSharp.Hardware.SuperIO.Access
{
    /// <summary>
    /// Defines the contract for mainboard chip access operations.
    /// </summary>
    public interface IMainboardChipAccess
    {
        #region Public

        /// <summary>
        /// Attempts to retrieve the detected mainboard chips.
        /// </summary>
        /// <param name="chips">Receives the detected chips on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether the chips were retrieved.</returns>
        bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to read a mainboard-chip register.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="space">The space used by the operation.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="bank">The bank used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="value">Receives the register value on success.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether the register was read.</returns>
        bool TryReadRegister(
            uint chipIndex,
            MainboardChipRegisterSpace space,
            byte registerIndex,
            byte bank,
            MainboardChipRegisterAccessFlags flags,
            out byte value,
            out DriverIoctlFailure? failure);

        /// <summary>
        /// Attempts to write a mainboard-chip register.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="space">The space used by the operation.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <param name="bank">The bank used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="failure">Receives the I/O control failure, or <see langword="null"/> on success.</param>
        /// <returns>Whether the register was written.</returns>
        bool TryWriteRegister(
            uint chipIndex,
            MainboardChipRegisterSpace space,
            byte registerIndex,
            byte value,
            byte bank,
            MainboardChipRegisterAccessFlags flags,
            out DriverIoctlFailure? failure);

        #endregion
    }
}
