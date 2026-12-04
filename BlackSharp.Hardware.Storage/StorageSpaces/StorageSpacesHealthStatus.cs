// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.StorageSpaces
{
    /// <summary>
    /// Health reported by Microsoft Storage Spaces for a pool or space, independent of
    /// the SMART health of its member disks.
    /// </summary>
    public enum StorageSpacesHealthStatus
    {
        /// <summary>
        /// The driver returned a state that has not been verified.
        /// </summary>
        Unknown,

        /// <summary>
        /// The pool or space is healthy.
        /// </summary>
        Healthy,

        /// <summary>
        /// The pool or space is accessible but degraded.
        /// </summary>
        Warning,

        /// <summary>
        /// The pool or space is unhealthy, for example read-only after losing members.
        /// </summary>
        Unhealthy
    }
}
