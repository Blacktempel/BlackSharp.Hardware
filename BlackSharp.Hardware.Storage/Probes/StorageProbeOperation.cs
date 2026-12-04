// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Defines individual probe operations that can provide disk data.
    /// </summary>
    public enum StorageProbeOperation
    {
        /// <summary>
        /// Selects the storage device descriptor operation.
        /// </summary>
        StorageDeviceDescriptor,

        /// <summary>
        /// Selects the storage adapter descriptor operation.
        /// </summary>
        StorageAdapterDescriptor,

        /// <summary>
        /// Selects the SCSI address operation.
        /// </summary>
        ScsiAddress,

        /// <summary>
        /// Selects the SMART version operation.
        /// </summary>
        SmartVersion,

        /// <summary>
        /// Selects the storage device number operation.
        /// </summary>
        StorageDeviceNumber,

        /// <summary>
        /// Selects the drive geometry ex operation.
        /// </summary>
        DriveGeometryEx,

        /// <summary>
        /// Selects the predict failure operation.
        /// </summary>
        PredictFailure,

        /// <summary>
        /// Selects the sff disk device protocol operation.
        /// </summary>
        SffDiskDeviceProtocol,

        /// <summary>
        /// Selects the standard ATA identify operation.
        /// </summary>
        StandardAtaIdentify,

        /// <summary>
        /// Selects the ATA SMART operation.
        /// </summary>
        AtaSmart,

        /// <summary>
        /// Selects the SCSI sat identify operation.
        /// </summary>
        ScsiSatIdentify,

        /// <summary>
        /// Selects the SCSI sat SMART operation.
        /// </summary>
        ScsiSatSmart,

        /// <summary>
        /// Selects the SCSI inquiry operation.
        /// </summary>
        ScsiInquiry,

        /// <summary>
        /// Selects the SCSI capacity operation.
        /// </summary>
        ScsiCapacity,

        /// <summary>
        /// Selects the vroc NVMe pass through operation.
        /// </summary>
        VrocNvmePassThrough,

        /// <summary>
        /// Selects the Intel raid miniport operation.
        /// </summary>
        IntelRaidMiniport,

        /// <summary>
        /// Selects the Intel raid miniport signature sweep operation.
        /// </summary>
        IntelRaidMiniportSignatureSweep,

        /// <summary>
        /// Selects the standard NVMe operation.
        /// </summary>
        StandardNvme,

        /// <summary>
        /// Selects the Intel NVMe operation.
        /// </summary>
        IntelNvme,

        /// <summary>
        /// Selects the Samsung NVMe SCSI operation.
        /// </summary>
        SamsungNvmeScsi,

        /// <summary>
        /// Selects the USB bridge operation.
        /// </summary>
        UsbBridge,

        /// <summary>
        /// Selects the USB mass storage operation.
        /// </summary>
        UsbMassStorage,

        /// <summary>
        /// Selects the USB vendor SCSI SMART operation.
        /// </summary>
        UsbVendorScsiSmart,

        /// <summary>
        /// Selects the mega raid miniport operation.
        /// </summary>
        MegaRaidMiniport,

        /// <summary>
        /// Selects the high point miniport operation.
        /// </summary>
        HighPointMiniport,

        /// <summary>
        /// Selects the csmi driver info operation.
        /// </summary>
        CsmiDriverInfo,

        /// <summary>
        /// Selects the csmi topology operation.
        /// </summary>
        CsmiTopology,

        /// <summary>
        /// Selects the csmi ATA operation.
        /// </summary>
        CsmiAta,

        /// <summary>
        /// Selects the csmi port composite operation.
        /// </summary>
        CsmiPortComposite,

        /// <summary>
        /// Selects the raid master port composite operation.
        /// </summary>
        RaidMasterPortComposite,

        /// <summary>
        /// Selects the raid port composite operation.
        /// </summary>
        RaidPortComposite,

        /// <summary>
        /// Selects the SCSI miniport port operation.
        /// </summary>
        ScsiMiniportPort,

        /// <summary>
        /// Selects the raid SCSI port operation.
        /// </summary>
        RaidScsiPort,

        /// <summary>
        /// Selects the raid sat port operation.
        /// </summary>
        RaidSatPort,

        /// <summary>
        /// Selects the raid controller port operation.
        /// </summary>
        RaidControllerPort,
    }
}
