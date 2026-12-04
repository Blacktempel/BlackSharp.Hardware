// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;

namespace BlackSharp.Hardware.Storage.Utilities
{
    /// <summary>
    /// Provides the SCSI pass through buffer implementation used by the hardware monitoring system.
    /// </summary>
    internal static class ScsiPassThroughBuffer
    {
        #region Public

        /// <summary>
        /// Builds header.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="CDBLength">The CDB length used by the operation.</param>
        /// <param name="senseLength">The sense length used by the operation.</param>
        /// <param name="dataIn">The data in used by the operation.</param>
        /// <param name="transferLength">The transfer length used by the operation.</param>
        /// <param name="timeoutSeconds">The timeout seconds used by the operation.</param>
        /// <param name="dataOffset">The data offset used by the operation.</param>
        /// <param name="senseOffset">The sense offset used by the operation.</param>
        public static void BuildHeader(
            byte[] buffer,
            byte CDBLength,
            byte senseLength,
            bool dataIn,
            int transferLength,
            uint timeoutSeconds,
            int dataOffset,
            int senseOffset)
        {
            Array.Clear(buffer, 0, Math.Min(buffer.Length, dataOffset));

            buffer.WriteUInt16LittleEndian(0, 56);

            buffer[6] = CDBLength;
            buffer[7] = senseLength;
            buffer[8] = dataIn ? (byte)1 : (byte)0;

            buffer.WriteUInt32LittleEndian(12, (uint)transferLength);
            buffer.WriteUInt32LittleEndian(16, timeoutSeconds      );

            buffer.WriteUInt64LittleEndian(24, (ulong)dataOffset);

            buffer.WriteUInt32LittleEndian(32, (uint)senseOffset);
        }

        #endregion
    }
}
