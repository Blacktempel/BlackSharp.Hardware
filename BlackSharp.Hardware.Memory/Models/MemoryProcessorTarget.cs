// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Identifies a logical processor through a driver-independent model.
    /// </summary>
    public readonly struct MemoryProcessorTarget
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryProcessorTarget"/> structure.
        /// </summary>
        /// <param name="group">The processor group.</param>
        /// <param name="number">The processor number within the group.</param>
        public MemoryProcessorTarget(ushort group, ushort number)
        {
            Group  = group;
            Number = number;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the processor group.
        /// </summary>
        public ushort Group { get; }

        /// <summary>
        /// Gets the processor number within the group.
        /// </summary>
        public ushort Number { get; }

        #endregion
    }
}
