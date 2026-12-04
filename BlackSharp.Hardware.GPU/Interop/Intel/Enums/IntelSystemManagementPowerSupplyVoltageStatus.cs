// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel system management power supply voltage status values.
    /// </summary>
    internal enum IntelSystemManagementPowerSupplyVoltageStatus
    {
        /// <summary>
        /// Indicates that the Intel system management power supply voltage status value could not be determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Identifies the normal Intel system management power supply voltage status option.
        /// </summary>
        Normal  = 1,

        /// <summary>
        /// Identifies the over Intel system management power supply voltage status option.
        /// </summary>
        Over    = 2,

        /// <summary>
        /// Identifies the under Intel system management power supply voltage status option.
        /// </summary>
        Under   = 3,
    }
}
