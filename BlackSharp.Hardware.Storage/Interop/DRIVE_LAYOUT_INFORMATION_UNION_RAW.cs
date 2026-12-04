// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents DRIVE LAYOUT INFORMATION UNION RAW data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Explicit)]
    public struct DRIVE_LAYOUT_INFORMATION_UNION_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the mbr value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public DRIVE_LAYOUT_INFORMATION_MBR_RAW Mbr;

        /// <summary>
        /// Carries the gpt value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public DRIVE_LAYOUT_INFORMATION_GPT_RAW Gpt;

        #endregion
    }
}
