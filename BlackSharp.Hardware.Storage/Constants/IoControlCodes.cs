// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the I/O control codes implementation used by the hardware monitoring system.
    /// </summary>
    public static class IoControlCodes
    {
        #region Fields

        /// <summary>
        /// Identifies the STORAGE QUERY PROPERTY device I/O control code.
        /// </summary>
        public const uint IOCTL_STORAGE_QUERY_PROPERTY = 0x002D1400;

        /// <summary>
        /// Identifies the STORAGE GET DEVICE NUMBER device I/O control code.
        /// </summary>
        public const uint IOCTL_STORAGE_GET_DEVICE_NUMBER = 0x002D1080;

        /// <summary>
        /// Identifies the STORAGE PREDICT FAILURE device I/O control code.
        /// </summary>
        public const uint IOCTL_STORAGE_PREDICT_FAILURE = 0x002D1100;

        /// <summary>
        /// Identifies the DISK GET DRIVE GEOMETRY EX device I/O control code.
        /// </summary>
        public const uint IOCTL_DISK_GET_DRIVE_GEOMETRY_EX = 0x000700A0;

        /// <summary>
        /// Identifies the DISK GET DRIVE LAYOUT EX device I/O control code.
        /// </summary>
        public const uint IOCTL_DISK_GET_DRIVE_LAYOUT_EX = 0x00070050;

        /// <summary>
        /// Identifies the control code that queries disk performance counters.
        /// </summary>
        public const uint IOCTL_DISK_PERFORMANCE = 0x00070020;

        /// <summary>
        /// Identifies the VOLUME GET VOLUME DISK EXTENTS device I/O control code.
        /// </summary>
        public const uint IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS = 0x00560000;

        /// <summary>
        /// Identifies the SCSI GET ADDRESS device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_GET_ADDRESS = 0x00041018;

        /// <summary>
        /// Identifies the SCSI PASS THROUGH device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_PASS_THROUGH = 0x0004D004;

        /// <summary>
        /// Identifies the SCSI MINIPORT device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_MINIPORT = 0x0004D008;

        /// <summary>
        /// Identifies the ATA PASS THROUGH device I/O control code.
        /// </summary>
        public const uint IOCTL_ATA_PASS_THROUGH = 0x0004D02C;

        /// <summary>
        /// Identifies the IDE PASS THROUGH device I/O control code.
        /// </summary>
        public const uint IOCTL_IDE_PASS_THROUGH = 0x0004D028;

        /// <summary>
        /// Identifies the SMART GET VERSION device I/O control code.
        /// </summary>
        public const uint IOCTL_SMART_GET_VERSION = 0x00074080;

        /// <summary>
        /// Identifies the SFFDISK QUERY DEVICE PROTOCOL device I/O control code.
        /// </summary>
        public const uint IOCTL_SFFDISK_QUERY_DEVICE_PROTOCOL = 0x00071E80;

        /// <summary>
        /// Identifies the Intel NVMe PASS THROUGH device I/O control code.
        /// </summary>
        public const uint IOCTL_INTEL_NVME_PASS_THROUGH = 0xF0002808;

        /// <summary>
        /// Identifies the SCSI MINIPORT IDENTIFY device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_MINIPORT_IDENTIFY = 0x001B0501;

        /// <summary>
        /// Identifies the SCSI MINIPORT read SMART ATTRIBS device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_MINIPORT_READ_SMART_ATTRIBS = 0x001B0502;

        /// <summary>
        /// Identifies the SCSI MINIPORT read SMART THRESHOLDS device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_MINIPORT_READ_SMART_THRESHOLDS = 0x001B0503;

        /// <summary>
        /// Identifies the SCSI MINIPORT ENABLE SMART device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_MINIPORT_ENABLE_SMART = 0x001B0504;

        /// <summary>
        /// Identifies the SCSI MINIPORT DISABLE SMART device I/O control code.
        /// </summary>
        public const uint IOCTL_SCSI_MINIPORT_DISABLE_SMART = 0x001B0505;

        /// <summary>
        /// Defines the fixed DFP SEND DRIVE command value used by this component.
        /// </summary>
        public const uint DFP_SEND_DRIVE_COMMAND = 0x0007C084;

        /// <summary>
        /// Defines the fixed DFP RECEIVE DRIVE DATA value used by this component.
        /// </summary>
        public const uint DFP_RECEIVE_DRIVE_DATA = 0x0007C088;

        /// <summary>
        /// Identifies the STORAGE CHECK VERIFY device I/O control code.
        /// </summary>
        public const uint IOCTL_STORAGE_CHECK_VERIFY = 0x002D4800;

        /// <summary>
        /// Identifies the <c>STORAGE_CHECK_VERIFY2</c> device I/O control code.
        /// </summary>
        public const uint IOCTL_STORAGE_CHECK_VERIFY2 = 0x002D0800;

        #endregion
    }
}
