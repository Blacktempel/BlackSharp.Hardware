// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Reads SPD field data from the underlying device or platform.
    /// </summary>
    internal static class SPDFieldReader
    {
        #region Public

        /// <summary>
        /// Processes read for the SPD field component.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <returns>The read entries.</returns>
        public static IReadOnlyList<MemorySPDField> Read(byte[] SPD, IEnumerable<SPDFieldDefinition> definitions)
        {
            var fields = new List<MemorySPDField>();

            // Decode every field definition whose declared byte range exists in the SPD image.
            foreach (var definition in definitions)
            {
                if (!ByteArrayExtensions.HasRange(SPD, definition.Offset, definition.Length))
                {
                    continue;
                }

                var valueBytes = ByteArrayExtensions.CopyRange(SPD, definition.Offset, definition.Length);

                var decodedValue = definition.Decoder != null
                    ? definition.Decoder(valueBytes)
                    : StringUtilities.ToHexString(valueBytes, 0, valueBytes.Length);

                fields.Add(
                    new MemorySPDField(
                        definition,
                        decodedValue,
                        StringUtilities.ToHexString(valueBytes, 0, valueBytes.Length)));
            }

            return fields;
        }

        #endregion
    }
}
