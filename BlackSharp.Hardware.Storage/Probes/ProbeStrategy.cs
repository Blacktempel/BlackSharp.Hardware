// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Defines probe strategy values.
    /// </summary>
    public enum ProbeStrategy
    {
        /// <summary>
        /// Indicates that no probe strategy option is selected.
        /// </summary>
        None,

        /// <summary>
        /// Identifies the generic storage probe probe strategy option.
        /// </summary>
        GenericStorageProbe,

        /// <summary>
        /// Identifies the PCI NVMe probe probe strategy option.
        /// </summary>
        PciNvmeProbe,

        /// <summary>
        /// Identifies the USB probe probe strategy option.
        /// </summary>
        UsbProbe,

        /// <summary>
        /// Identifies the sd mmc probe probe strategy option.
        /// </summary>
        SdMmcProbe,

        /// <summary>
        /// Identifies the raid probe probe strategy option.
        /// </summary>
        RaidProbe
    }
}
