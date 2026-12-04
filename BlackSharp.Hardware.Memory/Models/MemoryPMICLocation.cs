// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory PMIC location implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryPMICLocation
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryPMICLocation"/> class.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="deviceType">The device type involved in the operation.</param>
        /// <param name="isPresent">The is present used by the operation.</param>
        /// <param name="revisionID">The revision identifier.</param>
        /// <param name="vendorID0">The vendor ID 0 used by the operation.</param>
        /// <param name="vendorID1">The vendor ID 1 used by the operation.</param>
        public MemoryPMICLocation(
            int index,
            ushort address,
            string deviceType,
            bool isPresent = false,
            byte? revisionID = null,
            byte? vendorID0 = null,
            byte? vendorID1 = null)
        {
            Index      = index;
            Address    = address;
            DeviceType = deviceType ?? string.Empty;
            IsPresent  = isPresent;
            RevisionID = revisionID;
            VendorID0  = vendorID0;
            VendorID1  = vendorID1;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the index.
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// Gets the address.
        /// </summary>
        public ushort Address { get; }

        /// <summary>
        /// Gets the device type.
        /// </summary>
        public string DeviceType { get; }

        /// <summary>
        /// Gets a value indicating whether the present condition is present.
        /// </summary>
        public bool IsPresent { get; }

        /// <summary>
        /// Gets the revision identifier.
        /// </summary>
        public byte? RevisionID { get; }

        /// <summary>
        /// Gets the vendor ID 0.
        /// </summary>
        public byte? VendorID0 { get; }

        /// <summary>
        /// Gets the vendor ID 1.
        /// </summary>
        public byte? VendorID1 { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes with probe data for the memory PMIC location component.
        /// </summary>
        /// <param name="revisionID">The revision identifier.</param>
        /// <param name="vendorID0">The vendor ID 0 used by the operation.</param>
        /// <param name="vendorID1">The vendor ID 1 used by the operation.</param>
        /// <returns>The value produced by with probe data.</returns>
        public MemoryPMICLocation WithProbeData(byte revisionID, byte? vendorID0, byte? vendorID1)
        {
            return new MemoryPMICLocation(Index, Address, DeviceType, true, revisionID, vendorID0, vendorID1);
        }

        #endregion
    }
}
