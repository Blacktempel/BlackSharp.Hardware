// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Defines the supported memory voltage capability values.
    /// </summary>
    [Flags]
    public enum MemoryVoltageCapability
    {
        /// <summary>
        /// Indicates that no memory voltage capability option is selected.
        /// </summary>
        None     = 0,

        /// <summary>
        /// Identifies the nominal memory voltage capability option.
        /// </summary>
        Nominal  = 1 << 0,

        /// <summary>
        /// Identifies the operable memory voltage capability option.
        /// </summary>
        Operable = 1 << 1,

        /// <summary>
        /// Identifies the endurant memory voltage capability option.
        /// </summary>
        Endurant = 1 << 2,

        /// <summary>
        /// Identifies the present memory voltage capability option.
        /// </summary>
        Present  = 1 << 3,
    }
}
