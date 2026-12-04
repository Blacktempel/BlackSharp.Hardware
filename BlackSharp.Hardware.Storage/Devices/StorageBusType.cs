// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Devices
{
    /// <summary>
    /// Defines storage bus type values.
    /// </summary>
    public enum StorageBusType
    {
        /// <summary>
        /// Indicates that the storage bus type value could not be determined.
        /// </summary>
        Unknown           = 0,

        /// <summary>
        /// Identifies the SCSI storage bus type option.
        /// </summary>
        Scsi              = 1,

        /// <summary>
        /// Identifies the atapi storage bus type option.
        /// </summary>
        Atapi             = 2,

        /// <summary>
        /// Identifies the ATA storage bus type option.
        /// </summary>
        Ata               = 3,

        /// <summary>
        /// Identifies the ieee 1394 storage bus type option.
        /// </summary>
        Ieee1394          = 4,

        /// <summary>
        /// Identifies the ssa storage bus type option.
        /// </summary>
        Ssa               = 5,

        /// <summary>
        /// Identifies the fibre storage bus type option.
        /// </summary>
        Fibre             = 6,

        /// <summary>
        /// Identifies the USB storage bus type option.
        /// </summary>
        Usb               = 7,

        /// <summary>
        /// Identifies the RAID storage bus type option.
        /// </summary>
        RAID              = 8,

        /// <summary>
        /// Identifies the ISCSI storage bus type option.
        /// </summary>
        ISCSI             = 9,

        /// <summary>
        /// Identifies the SAS storage bus type option.
        /// </summary>
        Sas               = 10,

        /// <summary>
        /// Identifies the SATA storage bus type option.
        /// </summary>
        Sata              = 11,

        /// <summary>
        /// Identifies the sd storage bus type option.
        /// </summary>
        Sd                = 12,

        /// <summary>
        /// Identifies the mmc storage bus type option.
        /// </summary>
        Mmc               = 13,

        /// <summary>
        /// Identifies the virtual storage bus type option.
        /// </summary>
        Virtual           = 14,

        /// <summary>
        /// Identifies the file backed virtual storage bus type option.
        /// </summary>
        FileBackedVirtual = 15,

        /// <summary>
        /// Identifies the spaces storage bus type option.
        /// </summary>
        Spaces            = 16,

        /// <summary>
        /// Identifies the NVMe storage bus type option.
        /// </summary>
        Nvme              = 17,

        /// <summary>
        /// Identifies the scm storage bus type option.
        /// </summary>
        Scm               = 18,

        /// <summary>
        /// Identifies the ufs storage bus type option.
        /// </summary>
        Ufs = 19
    }
}
