// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel system management repair status values.
    /// </summary>
    internal enum IntelSystemManagementRepairStatus
    {
        /// <summary>
        /// Identifies the unsupported Intel system management repair status option.
        /// </summary>
        Unsupported  = 0,

        /// <summary>
        /// Identifies the not performed Intel system management repair status option.
        /// </summary>
        NotPerformed = 1,

        /// <summary>
        /// Identifies the performed Intel system management repair status option.
        /// </summary>
        Performed    = 2,
    }
}
