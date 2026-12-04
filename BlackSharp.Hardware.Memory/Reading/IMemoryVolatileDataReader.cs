// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads volatile data for a memory module.
    /// </summary>
    internal interface IMemoryVolatileDataReader
    {
        /// <summary>
        /// Reads live module data using the current snapshot.
        /// </summary>
        /// <param name="snapshot">The current module snapshot.</param>
        /// <returns>The volatile data from the read.</returns>
        MemoryVolatileData ReadVolatileData(MemoryModuleSnapshot snapshot);
    }
}
