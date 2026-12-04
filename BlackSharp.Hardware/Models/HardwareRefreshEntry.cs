// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Models
{
    /// <summary>
    /// Associates a top-level hardware instance with its monitor-local refresh revision.
    /// </summary>
    public readonly struct HardwareRefreshEntry
    {
        #region Constructor

        /// <summary>
        /// Creates an entry for a hardware instance at the supplied revision.
        /// </summary>
        /// <param name="hardware">The top-level hardware instance.</param>
        /// <param name="revision">The revision assigned by its monitor.</param>
        public HardwareRefreshEntry(IHardware hardware, long revision)
        {
            Hardware = hardware;
            Revision = revision;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the top-level hardware instance.
        /// </summary>
        public IHardware Hardware { get; }

        /// <summary>
        /// Gets the revision of the refresh attempt or discovery result applied to this instance.
        /// </summary>
        public long Revision { get; }

        #endregion
    }
}
