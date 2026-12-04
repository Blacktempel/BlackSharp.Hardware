// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Devices
{
    /// <summary>
    /// Defines storage transport kind values.
    /// </summary>
    public enum StorageTransportKind
    {
        /// <summary>
        /// Indicates that the storage transport kind value could not be determined.
        /// </summary>
        Unknown,

        /// <summary>
        /// Identifies the ATA storage transport kind option.
        /// </summary>
        Ata,

        /// <summary>
        /// Identifies the SCSI storage transport kind option.
        /// </summary>
        Scsi,

        /// <summary>
        /// Identifies the NVMe storage transport kind option.
        /// </summary>
        Nvme,

        /// <summary>
        /// Identifies the USB storage transport kind option.
        /// </summary>
        Usb,

        /// <summary>
        /// Identifies the sd storage transport kind option.
        /// </summary>
        Sd,

        /// <summary>
        /// Identifies the mmc storage transport kind option.
        /// </summary>
        Mmc,

        /// <summary>
        /// Identifies the raid storage transport kind option.
        /// </summary>
        Raid,

        /// <summary>
        /// Identifies the SAS storage transport kind option.
        /// </summary>
        Sas,

        /// <summary>
        /// Identifies the ahci storage transport kind option.
        /// </summary>
        Ahci,

        /// <summary>
        /// Identifies the virtual storage transport kind option.
        /// </summary>
        Virtual
    }
}
