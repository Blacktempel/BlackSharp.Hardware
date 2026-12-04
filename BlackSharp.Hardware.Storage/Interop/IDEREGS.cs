// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DEREGS data exchanged with the underlying platform.
    /// </summary>
    public struct IDEREGS
    {
        #region Fields

        /// <summary>
        /// Carries the b features reg value exchanged with the native API.
        /// </summary>
        public byte bFeaturesReg;

        /// <summary>
        /// Carries the b sector count reg value exchanged with the native API.
        /// </summary>
        public byte bSectorCountReg;

        /// <summary>
        /// Carries the b sector number reg value exchanged with the native API.
        /// </summary>
        public byte bSectorNumberReg;

        /// <summary>
        /// Carries the b cyl low reg value exchanged with the native API.
        /// </summary>
        public byte bCylLowReg;

        /// <summary>
        /// Carries the b cyl high reg value exchanged with the native API.
        /// </summary>
        public byte bCylHighReg;

        /// <summary>
        /// Carries the b drive head reg value exchanged with the native API.
        /// </summary>
        public byte bDriveHeadReg;

        /// <summary>
        /// Carries the b command reg value exchanged with the native API.
        /// </summary>
        public byte bCommandReg;

        /// <summary>
        /// Carries the b reserved value exchanged with the native API.
        /// </summary>
        public byte bReserved;

        #endregion
    }
}
