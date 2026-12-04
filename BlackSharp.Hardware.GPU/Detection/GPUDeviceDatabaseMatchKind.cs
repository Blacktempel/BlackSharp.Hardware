// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Defines the supported GPU device database match kind values.
    /// </summary>
    public enum GPUDeviceDatabaseMatchKind
    {
        /// <summary>
        /// Indicates that no GPU device database match kind option is selected.
        /// </summary>
        None           = 0,

        /// <summary>
        /// Identifies the exact device GPU device database match kind option.
        /// </summary>
        ExactDevice    = 1,

        /// <summary>
        /// Identifies the vendor wildcard GPU device database match kind option.
        /// </summary>
        VendorWildcard = 2,
    }
}
