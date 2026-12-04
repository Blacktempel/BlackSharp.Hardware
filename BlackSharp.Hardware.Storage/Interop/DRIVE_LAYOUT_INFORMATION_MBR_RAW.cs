// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DRIVE LAYOUT INFORMATION MBR RAW data exchanged with the underlying platform.
    /// </summary>
    public struct DRIVE_LAYOUT_INFORMATION_MBR_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the signature value exchanged with the native API.
        /// </summary>
        public uint Signature;

        /// <summary>
        /// Carries the check sum value exchanged with the native API.
        /// </summary>
        public uint CheckSum;

        #endregion
    }
}
