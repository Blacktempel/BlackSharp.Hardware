// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Defines the summarized SMART health status of a storage device.
    /// </summary>
    public enum StorageHealthStatus
    {
        /// <summary>
        /// The device health is good.
        /// </summary>
        Good,

        /// <summary>
        /// The device health should be monitored.
        /// </summary>
        Caution,

        /// <summary>
        /// The device health is critically low, but not yet in a failed state.
        /// </summary>
        Warning,

        /// <summary>
        /// The device health indicates a failed or failing state.
        /// </summary>
        Bad,
    }
}
