// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel system management PCI link status values.
    /// </summary>
    internal enum IntelSystemManagementPciLinkStatus
    {
        /// <summary>
        /// Indicates that the Intel system management PCI link status value could not be determined.
        /// </summary>
        Unknown         = 0,

        /// <summary>
        /// Identifies the good Intel system management PCI link status option.
        /// </summary>
        Good            = 1,

        /// <summary>
        /// Identifies the quality issues Intel system management PCI link status option.
        /// </summary>
        QualityIssues   = 2,

        /// <summary>
        /// Identifies the stability issues Intel system management PCI link status option.
        /// </summary>
        StabilityIssues = 3,
    }
}
