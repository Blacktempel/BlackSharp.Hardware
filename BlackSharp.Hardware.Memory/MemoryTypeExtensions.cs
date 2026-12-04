// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory
{
    /// <summary>
    /// Provides reusable operations for memory type.
    /// </summary>
    internal static class MemoryTypeExtensions
    {
        #region Internal

        /// <summary>
        /// Determines whether SPD memory type.
        /// </summary>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsSPDMemoryType(this MemoryType memoryType)
        {
            return memoryType.Any(MemoryType.DDR3, MemoryType.DDR4, MemoryType.DDR5);
        }

        #endregion
    }
}
