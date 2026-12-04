// SPDX-License-Identifier: MPL-2.0

using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Provides the Intel raid miniport constants implementation used by the hardware monitoring system.
    /// </summary>
    public static class IntelRaidMiniportConstants
    {
        #region Public

        /// <summary>
        /// Creates NVMe mini signature.
        /// </summary>
        /// <returns>The newly created NVMe mini signature entries.</returns>
        public static byte[] CreateNvmeMiniSignature()
        {
            return CreateEightByteSignature("NvmeMini");
        }

        /// <summary>
        /// Creates Intel mini signature.
        /// </summary>
        /// <returns>The newly created Intel mini signature entries.</returns>
        public static byte[] CreateIntelMiniSignature()
        {
            return CreateEightByteSignature("IntelNvm");
        }

        /// <summary>
        /// Creates NVMe raid signature.
        /// </summary>
        /// <returns>The newly created NVMe raid signature entries.</returns>
        public static byte[] CreateNvmeRaidSignature()
        {
            return CreateEightByteSignature("NvmeRAID");
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates eight byte signature.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The newly created eight byte signature entries.</returns>
        private static byte[] CreateEightByteSignature(string text)
        {
            var signature = new byte[8];

            var source = Encoding.ASCII.GetBytes(text ?? string.Empty);

            Array.Copy(source, signature, Math.Min(source.Length, signature.Length));

            return signature;
        }

        #endregion
    }
}
