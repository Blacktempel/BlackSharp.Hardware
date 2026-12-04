// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the Intel rst SATA member implementation used by the hardware monitoring system.
    /// </summary>
    internal class IntelRstSataMember
    {
        #region Properties

        /// <summary>
        /// Gets or sets the aggregate volume.
        /// </summary>
        public StorageDevice AggregateVolume { get; set; }

        /// <summary>
        /// Gets or sets the volumes associated with this instance.
        /// </summary>
        public List<StorageDevice> Volumes { get; set; }

        #endregion
    }
}
