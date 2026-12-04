// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Provides the file hash implementation used by the hardware monitoring system.
    /// </summary>
    internal static class FileHash
    {
        #region Public

        /// <summary>
        /// Calculates hash.
        /// </summary>
        /// <param name="file">The file used by the operation.</param>
        /// <returns>The calculated hash value.</returns>
        public static string CalculateHash(string file)
        {
            using (FileStream stream = File.OpenRead(file))
            {
                return CalculateHash(stream);
            }
        }

        /// <summary>
        /// Calculates hash.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>The calculated hash value.</returns>
        public static string CalculateHash(byte[] data)
        {
            using (var stream = new MemoryStream(data, false))
            {
                return CalculateHash(stream);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Calculates hash.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <returns>The calculated hash value.</returns>
        private static string CalculateHash(Stream stream)
        {
            using (SHA3_512 sha = SHA3_512.Create())
            {
                var hash    = sha.ComputeHash(stream);
                var builder = new StringBuilder(hash.Length * 2);

                foreach (var value in hash)
                {
                    builder.Append(value.ToString("x2"));
                }

                return builder.ToString();
            }
        }

        #endregion
    }
}
