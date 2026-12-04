// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Provides the memory SMBus controller filter implementation used by the hardware monitoring system.
    /// </summary>
    internal static class MemorySMBusControllerFilter
    {
        #region Public

        /// <summary>
        /// Determines whether SPD readable.
        /// </summary>
        /// <param name="type">The type used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSPDReadable(MemorySMBusControllerType type)
        {
            return type == MemorySMBusControllerType.IntelSkylakeIMC
                || type == MemorySMBusControllerType.NuvotonNct679x
                || type == MemorySMBusControllerType.IntelI801
                || type == MemorySMBusControllerType.AmdPiix4;
        }

        #endregion
    }
}
