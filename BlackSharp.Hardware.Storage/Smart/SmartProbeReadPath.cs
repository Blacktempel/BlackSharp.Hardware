// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Defines the supported SMART probe read path values.
    /// </summary>
    internal enum SmartProbeReadPath
    {
        /// <summary>
        /// Indicates that the SMART probe read path value could not be determined.
        /// </summary>
        Unknown,

        /// <summary>
        /// Identifies the ATA pass through SMART probe read path option.
        /// </summary>
        AtaPassThrough,

        /// <summary>
        /// Identifies the ide pass through SMART probe read path option.
        /// </summary>
        IdePassThrough,

        /// <summary>
        /// Identifies the dfp SMART probe read path option.
        /// </summary>
        Dfp,

        /// <summary>
        /// Identifies the SCSI miniport SMART probe read path option.
        /// </summary>
        ScsiMiniport,

        /// <summary>
        /// Identifies the optional internal SCSI request through the driver.
        /// </summary>
        DriverScsi
    }
}
