// SPDX-License-Identifier: MPL-2.0

using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the Intel NVMe constants implementation used by the hardware monitoring system.
    /// </summary>
    public static class IntelNvmeConstants
    {
        #region Public

        /// <summary>
        /// Creates Intel signature.
        /// </summary>
        /// <returns>The newly created Intel signature entries.</returns>
        public static byte[] CreateIntelSignature()
        {
            var signature = new byte[8];

            var source = Encoding.ASCII.GetBytes("IntelNVM");

            Array.Copy(source, signature, Math.Min(source.Length, signature.Length));

            return signature;
        }

        /// <summary>
        /// Processes make CDW0 for the Intel NVMe constants component.
        /// </summary>
        /// <param name="opcode">The opcode used by the operation.</param>
        /// <param name="commandID">The command ID used by the operation.</param>
        /// <returns>The value produced by make CDW0.</returns>
        public static uint MakeCdw0(byte opcode, ushort commandID)
        {
            return (uint)opcode | ((uint)commandID << 16);
        }

        /// <summary>
        /// Processes make get log page CDW10 for the Intel NVMe constants component.
        /// </summary>
        /// <param name="logPageID">The log page ID used by the operation.</param>
        /// <param name="dataLength">The data length used by the operation.</param>
        /// <returns>The value produced by make get log page CDW10.</returns>
        public static uint MakeGetLogPageCdw10(byte logPageID, int dataLength)
        {
            int dwords = dataLength / 4;

            if (dwords > 0)
            {
                dwords -= 1;
            }

            return (uint)logPageID | ((uint)dwords << 16);
        }

        #endregion
    }
}
