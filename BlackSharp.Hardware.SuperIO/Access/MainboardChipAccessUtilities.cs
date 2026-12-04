// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;

namespace BlackSharp.Hardware.SuperIO.Access
{
    /// <summary>
    /// Provides reusable operations for mainboard chip access.
    /// </summary>
    internal static class MainboardChipAccessUtilities
    {
        #region Public

        /// <summary>
        /// Reads runtime register from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The runtime register value, or <see langword="null"/> if the driver read failed.</returns>
        public static byte? ReadRuntimeRegister(IMainboardChipAccess access, uint chipIndex, ushort register)
        {
            return access.TryReadRegister(chipIndex, MainboardChipRegisterSpace.Runtime, checked((byte)register), 0, MainboardChipRegisterAccessFlags.None, out var value, out _)
                 ? value
                 : null;
        }

        #endregion
    }
}
