// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Devices
{
    /// <summary>
    /// Defines storage controller family values.
    /// </summary>
    public enum StorageControllerFamily
    {
        /// <summary>
        /// Indicates that the storage controller family value could not be determined.
        /// </summary>
        Unknown,

        /// <summary>
        /// Identifies the generic storage controller family option.
        /// </summary>
        Generic,

        /// <summary>
        /// Identifies the USB stor storage controller family option.
        /// </summary>
        UsbStor,

        /// <summary>
        /// Identifies the uasp stor storage controller family option.
        /// </summary>
        UaspStor,

        /// <summary>
        /// Identifies the stor NVMe storage controller family option.
        /// </summary>
        StorNvme,

        /// <summary>
        /// Identifies the Intel rst storage controller family option.
        /// </summary>
        IntelRst,

        /// <summary>
        /// Identifies the Intel vroc storage controller family option.
        /// </summary>
        IntelVroc,

        /// <summary>
        /// Identifies the mega raid storage controller family option.
        /// </summary>
        MegaRaid,

        /// <summary>
        /// Identifies the lsi SAS storage controller family option.
        /// </summary>
        LsiSas,

        /// <summary>
        /// Identifies the rocket raid storage controller family option.
        /// </summary>
        RocketRaid,

        /// <summary>
        /// Identifies the Realtek sd storage controller family option.
        /// </summary>
        RealtekSd,

        /// <summary>
        /// Identifies the ahci storage controller family option.
        /// </summary>
        Ahci,

        /// <summary>
        /// Identifies the AMD SATA storage controller family option.
        /// </summary>
        AmdSata,

        /// <summary>
        /// Identifies the ASUS bridge storage controller family option.
        /// </summary>
        AsusBridge,

        /// <summary>
        /// Identifies the virtual disk storage controller family option.
        /// </summary>
        VirtualDisk
    }
}
