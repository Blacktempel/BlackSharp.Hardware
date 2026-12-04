// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Creates mega raid miniport structure instances from the available platform data.
    /// </summary>
    internal static class MegaRaidMiniportStructureFactory
    {
        #region Public

        /// <summary>
        /// Creates srb I/O control.
        /// </summary>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>A new srb I/O control instance.</returns>
        public static SRB_IO_CONTROL CreateSrbIoControl(string signature, uint length)
        {
            var srb = new SRB_IO_CONTROL();

            srb.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            srb.Signature    = new byte[8];
            srb.Timeout      = 0;
            srb.ControlCode  = 0;
            srb.ReturnCode   = 0;
            srb.Length       = length;

            if (!string.IsNullOrEmpty(signature))
            {
                var signatureBytes = Encoding.ASCII.GetBytes(signature);

                Buffer.BlockCopy(signatureBytes, 0, srb.Signature, 0, Math.Min(signatureBytes.Length, srb.Signature.Length));
            }

            return srb;
        }

        #endregion
    }
}
