// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents ATA PASS THROUGH EX WITH BUFFERS data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct ATA_PASS_THROUGH_EX_WITH_BUFFERS
    {
        #region Fields

        /// <summary>
        /// Carries the apt value exchanged with the native API.
        /// </summary>
        public ATA_PASS_THROUGH_EX Apt;

        /// <summary>
        /// Carries the filler value exchanged with the native API.
        /// </summary>
        public uint   Filler;

        /// <summary>
        /// Stores the known buf entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 512)]
        public byte[] Buf;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static ATA_PASS_THROUGH_EX_WITH_BUFFERS CreateDefault()
        {
            var value = new ATA_PASS_THROUGH_EX_WITH_BUFFERS();

            value.Buf = new byte[512];

            return value;
        }

        #endregion
    }
}
