// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Pnp
{
    /// <summary>
    /// Provides the PnP disk node implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class PnpDiskNode
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PnpDiskNode"/> class.
        /// </summary>
        public PnpDiskNode()
        {
            DevicePath           = string.Empty;
            DeviceInstanceID     = string.Empty;
            ParentInstanceID     = string.Empty;
            DeviceDescription    = string.Empty;
            FriendlyName         = string.Empty;
            HardwareID           = string.Empty;
            ParentHardwareID     = string.Empty;
            ParentClass          = string.Empty;
            ParentService        = string.Empty;
            ParentDisplayName    = string.Empty;
            ControllerIdentifier = string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the device path.
        /// </summary>
        public string DevicePath { get; set; }

        /// <summary>
        /// Gets or sets the device instance identifier.
        /// </summary>
        public string DeviceInstanceID { get; set; }

        /// <summary>
        /// Gets or sets the parent instance identifier.
        /// </summary>
        public string ParentInstanceID { get; set; }

        /// <summary>
        /// Gets or sets the device description.
        /// </summary>
        public string DeviceDescription { get; set; }

        /// <summary>
        /// Gets or sets the friendly name.
        /// </summary>
        public string FriendlyName { get; set; }

        /// <summary>
        /// Gets or sets the hardware identifier.
        /// </summary>
        public string HardwareID { get; set; }

        /// <summary>
        /// Gets or sets the parent hardware identifier.
        /// </summary>
        public string ParentHardwareID { get; set; }

        /// <summary>
        /// Gets or sets the parent class.
        /// </summary>
        public string ParentClass { get; set; }

        /// <summary>
        /// Gets or sets the parent service.
        /// </summary>
        public string ParentService { get; set; }

        /// <summary>
        /// Gets or sets the parent display name.
        /// </summary>
        public string ParentDisplayName { get; set; }

        /// <summary>
        /// Gets or sets the controller identifier.
        /// </summary>
        public string ControllerIdentifier { get; set; }

        /// <summary>
        /// Gets or sets whether the disk interface has a USB connection in its parent topology.
        /// </summary>
        public bool IsUsbConnected { get; set; }

        /// <summary>
        /// Gets or sets whether the Windows device tree identifies an Intel RAID service above the disk.
        /// </summary>
        internal bool HasIntelRaidAncestor { get; set; }

        #endregion
    }
}
