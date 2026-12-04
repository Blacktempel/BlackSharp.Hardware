// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT CONTROLLER INFO V 2 data exchanged with the underlying platform.
    /// </summary>
    internal struct HPT_CONTROLLER_INFO_V2
    {
        #region Fields

        /// <summary>
        /// Carries the chip type value exchanged with the native API.
        /// </summary>
        public byte ChipType;

        /// <summary>
        /// Carries the interrupt level value exchanged with the native API.
        /// </summary>
        public byte InterruptLevel;

        /// <summary>
        /// Carries the num buses value exchanged with the native API.
        /// </summary>
        public byte NumBuses;

        /// <summary>
        /// Carries the chip flags value exchanged with the native API.
        /// </summary>
        public byte   ChipFlags;

        /// <summary>
        /// Stores the known product ID entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 36)]
        public byte[] ProductID;

        /// <summary>
        /// Stores the known vendor ID entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 36)]
        public byte[] VendorID;

        /// <summary>
        /// Carries the group ID value exchanged with the native API.
        /// </summary>
        public uint GroupID;

        /// <summary>
        /// Carries the PCI tree value exchanged with the native API.
        /// </summary>
        public byte PciTree;

        /// <summary>
        /// Carries the PCI bus value exchanged with the native API.
        /// </summary>
        public byte PciBus;

        /// <summary>
        /// Carries the PCI device value exchanged with the native API.
        /// </summary>
        public byte PciDevice;

        /// <summary>
        /// Carries the PCI function value exchanged with the native API.
        /// </summary>
        public byte PciFunction;

        /// <summary>
        /// Carries the ex flags value exchanged with the native API.
        /// </summary>
        public uint ExFlags;

        #endregion
    }
}
