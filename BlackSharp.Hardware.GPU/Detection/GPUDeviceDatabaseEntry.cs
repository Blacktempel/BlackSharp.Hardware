// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Provides the GPU device database entry implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUDeviceDatabaseEntry
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUDeviceDatabaseEntry"/> class.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <param name="deviceClass">The device class involved in the operation.</param>
        /// <param name="deviceFamilyCode">The device family code involved in the operation.</param>
        /// <param name="deviceFlags">The device flags involved in the operation.</param>
        /// <param name="deviceRouting">The device routing involved in the operation.</param>
        /// <param name="providerFamily">The provider family used by the operation.</param>
        internal GPUDeviceDatabaseEntry(
            ushort vendorID,
            ushort deviceID,
            uint deviceClass,
            uint deviceFamilyCode,
            uint deviceFlags,
            uint deviceRouting,
            uint providerFamily)
        {
            VendorID         = vendorID;
            DeviceID         = deviceID;
            DeviceClass      = deviceClass;
            DeviceFamilyCode = deviceFamilyCode;
            DeviceFlags      = deviceFlags;
            DeviceRouting    = deviceRouting;
            ProviderFamily   = providerFamily;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the device identifier.
        /// </summary>
        public ushort DeviceID { get; }

        /// <summary>
        /// Gets the device class.
        /// </summary>
        public uint DeviceClass { get; }

        /// <summary>
        /// Gets the device family code.
        /// </summary>
        public uint DeviceFamilyCode { get; }

        /// <summary>
        /// Gets the device flags.
        /// </summary>
        public uint DeviceFlags { get; }

        /// <summary>
        /// Gets the provider family.
        /// </summary>
        public uint ProviderFamily { get; }

        /// <summary>
        /// Gets the device routing.
        /// </summary>
        public uint DeviceRouting { get; }

        /// <summary>
        /// Gets the vendor identifier.
        /// </summary>
        public ushort VendorID { get; }

        #endregion
    }
}
