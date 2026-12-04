// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Provides the memory module discovery result implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class MemoryModuleDiscoveryResult
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryModuleDiscoveryResult"/> class.
        /// </summary>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <param name="locations">The locations used by the operation.</param>
        /// <param name="isComplete">The is complete used by the operation.</param>
        public MemoryModuleDiscoveryResult(
            MemoryType memoryType,
            IReadOnlyList<MemoryModuleLocation> locations,
            bool isComplete)
        {
            MemoryType = memoryType;
            Locations  = locations?.ToArray() ?? Array.Empty<MemoryModuleLocation>();
            IsComplete = isComplete;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether the complete condition is present.
        /// </summary>
        public bool IsComplete { get; }

        /// <summary>
        /// Gets the locations associated with this instance.
        /// </summary>
        public IReadOnlyList<MemoryModuleLocation> Locations { get; }

        /// <summary>
        /// Gets the memory type.
        /// </summary>
        public MemoryType MemoryType { get; }

        #endregion
    }
}
