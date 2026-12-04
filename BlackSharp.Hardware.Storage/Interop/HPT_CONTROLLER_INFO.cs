// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT CONTROLLER INFO data exchanged with the underlying platform.
    /// </summary>
    internal struct HPT_CONTROLLER_INFO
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

        #endregion
    }
}
