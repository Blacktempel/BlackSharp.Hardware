// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.StorageSpaces
{
    /// <summary>
    /// Operational state reported for a Microsoft Storage Spaces virtual disk.
    /// Multiple states can be reported at once.
    /// </summary>
    public enum StorageSpaceOperationalStatus
    {
        /// <summary>
        /// The returned code has not been verified.
        /// </summary>
        Unknown,

        /// <summary>
        /// The space is operating normally.
        /// </summary>
        OK,

        /// <summary>
        /// The space is being configured, maintained or repaired.
        /// </summary>
        InService,

        /// <summary>
        /// The space is accessible but has lost redundancy.
        /// </summary>
        Degraded,

        /// <summary>
        /// The space is visible but is not attached as a disk device.
        /// </summary>
        Detached,

        /// <summary>
        /// There are insufficient members to regenerate all data.
        /// </summary>
        Incomplete
    }
}
