// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides Intel NVMe constants.
    /// </summary>
    public static class IntelNvmeConstants
    {
        #region Public

        /// <summary>
        /// Creates the eight-byte Intel miniport signature.
        /// </summary>
        /// <returns>The Intel miniport signature bytes.</returns>
        public static byte[] CreateIntelSignature()
        {
            return IntelRaidMiniportConstants.CreateIntelMiniSignature();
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
