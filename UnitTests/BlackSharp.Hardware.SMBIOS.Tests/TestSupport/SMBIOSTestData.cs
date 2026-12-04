// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using System.Text;

namespace BlackSharp.Hardware.SMBIOS.Tests.TestSupport
{
    /// <summary>
    /// Provides the SMBIOS test data implementation used by the hardware monitoring system.
    /// </summary>
    internal static class SMBIOSTestData
    {
        #region Internal

        /// <summary>
        /// Verifies that create end of table.
        /// </summary>
        /// <returns>The newly created end of table entries.</returns>
        internal static byte[] CreateEndOfTable()
        {
            return CreateStructure(new byte[] { 127, 4, 0xFF, 0xFF });
        }

        /// <summary>
        /// Verifies that create raw SMBIOS data.
        /// </summary>
        /// <param name="major">The major used by the operation.</param>
        /// <param name="minor">The minor used by the operation.</param>
        /// <param name="dmiRevision">The DMI revision used by the operation.</param>
        /// <param name="used20CallingMethod">The used 20 calling method used by the operation.</param>
        /// <param name="structures">The structures used by the operation.</param>
        /// <returns>The newly created raw SMBIOS data entries.</returns>
        internal static byte[] CreateRawSMBIOSData(
            byte major,
            byte minor,
            byte dmiRevision,
            bool used20CallingMethod,
            params byte[][] structures)
        {
            var tableLength = structures.Sum(structure => structure.Length);
            var result      = new byte[8 + tableLength];

            result[0] = used20CallingMethod ? (byte)1 : (byte)0;
            result[1] = major;
            result[2] = minor;
            result[3] = dmiRevision;

            result.WriteUInt32LittleEndian(4, (uint)tableLength);

            int offset = 8;

            foreach (var structure in structures)
            {
                Array.Copy(structure, 0, result, offset, structure.Length);

                offset += structure.Length;
            }

            return result;
        }

        /// <summary>
        /// Verifies that create structure.
        /// </summary>
        /// <param name="formattedData">The formatted data used by the operation.</param>
        /// <param name="strings">The strings used by the operation.</param>
        /// <returns>The newly created structure entries.</returns>
        internal static byte[] CreateStructure(byte[] formattedData, params string[] strings)
        {
            var result = new List<byte>(formattedData);

            foreach (var value in strings)
            {
                result.AddRange(Encoding.UTF8.GetBytes(value));

                result.Add(0);
            }

            result.Add(0);

            if (strings.Length == 0)
            {
                result.Add(0);
            }

            return result.ToArray();
        }

        #endregion
    }
}
