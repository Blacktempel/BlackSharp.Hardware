// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.ACPI.Models;
using System.Text;

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Validates firmware-provided ACPI table lengths and signatures.
    /// </summary>
    internal static class ACPITableValidator
    {
        #region Fields

        /// <summary>
        /// Limits a single diagnostic table to sixteen mebibytes.
        /// </summary>
        internal const int MaximumTableSize = 16 * 1024 * 1024;

        /// <summary>
        /// The ACPI header includes OEM and checksum fields after the signature and length.
        /// </summary>
        private const int StandardHeaderSize = 36;

        /// <summary>
        /// FACS has a shorter nonstandard header without a checksum.
        /// </summary>
        private const int FacsHeaderSize = 8;

        #endregion

        #region Internal

        /// <summary>
        /// Creates a table only when its signature and declared length match the returned bytes.
        /// </summary>
        /// <param name="name">The operating-system table-instance name.</param>
        /// <param name="data">The bytes returned by the operating system.</param>
        /// <param name="table">Receives the validated table.</param>
        /// <returns><see langword="true"/> when the bytes contain a complete ACPI table.</returns>
        internal static bool TryCreate(string name, byte[] data, out ACPITable table)
        {
            table = null;

            if (data == null || data.Length < FacsHeaderSize || data.Length > MaximumTableSize)
            {
                return false;
            }

            if (name == "RSDP")
            {
                if (data.Length < 20 || Encoding.ASCII.GetString(data, 0, 8) != "RSD PTR ")
                {
                    return false;
                }

                table = new ACPITable(name, "RSDP", data);
                return true;
            }

            var signature = Encoding.ASCII.GetString(data, 0, 4);
            var minimum   = signature == "FACS" ? FacsHeaderSize : StandardHeaderSize;

            if (data.Length < minimum || BitConverter.ToUInt32(data, 4) != data.Length)
            {
                return false;
            }

            // Validate that the signature contains only uppercase letters, digits or underscores.
            for (int index = 0; index < signature.Length; ++index)
            {
                var character = signature[index];

                if (!((character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9') || character == '_'))
                {
                    return false;
                }
            }

            table = new ACPITable(name, signature, data);

            return true;
        }

        #endregion
    }
}
