// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Provides the GPU device identity implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUDeviceIdentity
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUDeviceIdentity"/> class.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <param name="subsystemVendorID">The subsystem vendor identifier.</param>
        /// <param name="subsystemDeviceID">The subsystem device identifier.</param>
        /// <param name="revisionID">The revision identifier.</param>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="deviceInstanceID">The device instance identifier.</param>
        /// <param name="description">The description used by the operation.</param>
        /// <param name="friendlyName">The friendly name used by the operation.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="service">The service used by the operation.</param>
        /// <param name="driverKey">The driver key used by the operation.</param>
        /// <param name="locationInformation">The location information used by the operation.</param>
        /// <param name="locationPath">The location path used by the operation.</param>
        /// <param name="physicalDeviceObjectName">The physical device object name involved in the operation.</param>
        /// <param name="registryData">The registry data used by the operation.</param>
        public GPUDeviceIdentity(
            int index,
            ushort vendorID,
            ushort deviceID,
            ushort? subsystemVendorID,
            ushort? subsystemDeviceID,
            byte? revisionID,
            GPUPciAddress pciAddress,
            string deviceInstanceID,
            string description,
            string friendlyName,
            string manufacturer,
            string service,
            string driverKey,
            string locationInformation,
            string locationPath,
            string physicalDeviceObjectName,
            GPURegistryData registryData)
        {
            Index                    = index;
            VendorID                 = vendorID;
            DeviceID                 = deviceID;
            SubsystemVendorID        = subsystemVendorID;
            SubsystemDeviceID        = subsystemDeviceID;
            RevisionID               = revisionID;
            PciAddress               = pciAddress;
            DeviceInstanceID         = deviceInstanceID         ?? string.Empty;
            Description              = description              ?? string.Empty;
            FriendlyName             = friendlyName             ?? string.Empty;
            Manufacturer             = manufacturer             ?? string.Empty;
            Service                  = service                  ?? string.Empty;
            DriverKey                = driverKey                ?? string.Empty;
            LocationInformation      = locationInformation      ?? string.Empty;
            LocationPath             = locationPath             ?? string.Empty;
            PhysicalDeviceObjectName = physicalDeviceObjectName ?? string.Empty;
            RegistryData             = registryData             ?? new GPURegistryData();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the description.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Gets the device identifier.
        /// </summary>
        public ushort DeviceID { get; }

        /// <summary>
        /// Gets the device instance identifier.
        /// </summary>
        public string DeviceInstanceID { get; }

        /// <summary>
        /// Gets the driver key.
        /// </summary>
        public string DriverKey { get; }

        /// <summary>
        /// Gets the friendly name.
        /// </summary>
        public string FriendlyName { get; }

        /// <summary>
        /// Gets the index.
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// Gets the location information.
        /// </summary>
        public string LocationInformation { get; }

        /// <summary>
        /// Gets the location path.
        /// </summary>
        public string LocationPath { get; }

        /// <summary>
        /// Gets the manufacturer.
        /// </summary>
        public string Manufacturer { get; }

        /// <summary>
        /// Gets the PCI address.
        /// </summary>
        public GPUPciAddress PciAddress { get; }

        /// <summary>
        /// Gets the physical device object name.
        /// </summary>
        public string PhysicalDeviceObjectName { get; }

        /// <summary>
        /// Gets the registry data.
        /// </summary>
        public GPURegistryData RegistryData { get; }

        /// <summary>
        /// Gets the revision identifier.
        /// </summary>
        public byte? RevisionID { get; }

        /// <summary>
        /// Gets the service.
        /// </summary>
        public string Service { get; }

        /// <summary>
        /// Gets the subsystem device identifier.
        /// </summary>
        public ushort? SubsystemDeviceID { get; }

        /// <summary>
        /// Gets the subsystem vendor identifier.
        /// </summary>
        public ushort? SubsystemVendorID { get; }

        /// <summary>
        /// Gets the vendor identifier.
        /// </summary>
        public ushort VendorID { get; }

        /// <summary>
        /// Gets or sets the corresponding WDDM adapter LUID and physical index, or <see langword="null"/> when unresolved.
        /// </summary>
        internal WindowsGPUAdapterIdentity? WindowsAdapter { get; set; }

        #endregion
    }
}
