// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads system-memory snapshots for the hardware monitoring pipeline.
    /// </summary>
    internal interface ISystemMemoryReader
    {
        /// <summary>
        /// Reads the current system-memory snapshot.
        /// </summary>
        /// <returns>The current system-memory snapshot.</returns>
        SystemMemorySnapshot Read();
    }
}
