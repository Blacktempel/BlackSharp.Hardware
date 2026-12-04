// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Models;
using System.Text;

namespace BlackSharp.Hardware.EmbeddedController.Reader
{
    /// <summary>
    /// Decodes full SDR records and their numeric conversion formula from IPMI 2.0 section 43.1.
    /// </summary>
    internal static class IPMISensorDecoder
    {
        #region Fields

        /// <summary>
        /// Locates the full-record name type and length.
        /// </summary>
        private const int NameCodeOffset = 47;

        /// <summary>
        /// Defines the IPMI BCD-plus character set.
        /// </summary>
        private const string BcdCharacters = "0123456789 -.:,_";

        #endregion

        #region Public

        /// <summary>
        /// Parses a complete full sensor record for a supported numeric unit on the local BMC.
        /// </summary>
        /// <param name="record">The record including its five-byte header.</param>
        /// <param name="descriptor">Receives the decoded sensor.</param>
        /// <returns>Whether the record describes a locally readable sensor with supported conversion.</returns>
        public static bool TryParse(byte[] record, out IPMISensorDescriptor descriptor)
        {
            descriptor = null;

            // Only local full-sensor records with supported analog formats and conversion functions can be read directly.
            if (record == null || record.Length <= NameCodeOffset || record.Length != record[4] + 5
             || record[2] != 0x51 || record[3] != 1 || record[5] != 0x20 || (record[6] & 0xF0) != 0
             || record[7] == 0xFF || (record[20] >> 6) == 3 || (record[20] & 0x3E) != 0
             || (record[23] & 0x7F) > 11)
            {
                return false;
            }

            var nameLength = record[NameCodeOffset] & 0x1F;
            var encoding   = record[NameCodeOffset] >> 6;

            // The length counts characters; packed encodings and UTF-16 require different numbers of bytes.
            var encodedLength = encoding switch
            {
                0 => nameLength * 2,
                1 => (nameLength + 1) / 2,
                2 => (nameLength * 6 + 7) / 8,
                _ => nameLength
            };

            if (nameLength > 16 || encodedLength > 16 || (record[NameCodeOffset] & 0x20) != 0
             || (encoding == 3 && nameLength == 1) || NameCodeOffset + 1 + encodedLength > record.Length
             || !TryGetUnit(record[21], (record[20] & 1) != 0, out var sensorType, out var unit))
            {
                return false;
            }

            var name = DecodeName(record, NameCodeOffset + 1, nameLength, encoding);

            descriptor = new IPMISensorDescriptor
            {
                RecordID       = (ushort)(record[0] | (record[1] << 8)),
                Lun            = (byte)(record[6] & 3),
                Number         = record[7],
                Name           = string.IsNullOrWhiteSpace(name)
                    ? SensorNameTranslation.GetText(SensorNameKey.SensorNumber, record[7])
                    : name,
                SensorType     = sensorType,
                Unit           = unit,
                BaseUnit       = (record[20] & 1) != 0 ? (byte)0 : record[21],
                AnalogFormat   = (byte)(record[20] >> 6),
                Linearization  = (byte)(record[23] & 0x7F),
                // M and B span ten signed bits; the two decimal exponents are separate signed nibbles.
                M              = Signed(record[24] | ((record[25] & 0xC0) << 2), 10),
                B              = Signed(record[26] | ((record[27] & 0xC0) << 2), 10),
                ResultExponent = Signed(record[29] >> 4, 4),
                OffsetExponent = Signed(record[29] & 0x0F, 4),
            };

            return true;
        }

        /// <summary>
        /// Converts a valid raw reading to the shared hardware unit, normalizing temperatures to Celsius.
        /// </summary>
        /// <param name="descriptor">The full sensor record coefficients.</param>
        /// <param name="raw">The unsigned wire byte.</param>
        /// <param name="value">Receives the converted value.</param>
        /// <returns>Whether the result is finite and has a defined conversion.</returns>
        public static bool TryConvert(IPMISensorDescriptor descriptor, byte raw, out double value)
        {
            // Interpret the wire byte before applying coefficients; signed sensors can use either complement format.
            double reading = descriptor.AnalogFormat switch
            {
                0 => raw,
                1 => (raw & 0x80) != 0 ? -((~raw) & 0x7F) : raw,
                2 => unchecked((sbyte)raw),
                _ => double.NaN
            };

            // IPMI first applies (M * raw + B * 10^Bexp) * 10^Rexp, then the selected linearization function.
            var scaled = (descriptor.M * reading + descriptor.B * Math.Pow(10, descriptor.OffsetExponent))
                       * Math.Pow(10, descriptor.ResultExponent);

            value = descriptor.Linearization switch
            {
                0  => scaled,
                1  => Math.Log(scaled),
                2  => Math.Log10(scaled),
                3  => Math.Log(scaled, 2),
                4  => Math.Exp(scaled),
                5  => Math.Pow(10, scaled),
                6  => Math.Pow(2, scaled),
                7  => 1 / scaled,
                8  => scaled * scaled,
                9  => scaled * scaled * scaled,
                10 => Math.Sqrt(scaled),
                11 => scaled < 0 ? -Math.Pow(-scaled, 1d / 3d) : Math.Pow(scaled, 1d / 3d),
                _  => double.NaN
            };

            // The shared sensor model stores Celsius.
            if (descriptor.BaseUnit == 2)
            {
                value = TemperatureConverter.FahrenheitToCelsius((float)value);
            }
            else if (descriptor.BaseUnit == 3)
            {
                value = TemperatureConverter.KelvinToCelsius((float)value);
            }

            // Treat undefined logarithms, roots, and division results as unavailable readings.
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        #endregion

        #region Private

        /// <summary>
        /// Sign-extends an explicitly sized IPMI integer.
        /// </summary>
        private static int Signed(int value, int bits)
        {
            var sign = 1 << (bits - 1);

            // Sign-extend the declared bit width using arithmetic.
            return (value ^ sign) - sign;
        }

        /// <summary>
        /// Maps only units whose meaning can be preserved by the shared sensor model.
        /// </summary>
        private static bool TryGetUnit(byte baseUnit, bool percentage, out MainboardSensorType type, out string unit)
        {
            type = MainboardSensorType.Other;
            unit = string.Empty;

            if (percentage)
            {
                unit = HardwareUnits.Percent;
                return true;
            }

            switch (baseUnit)
            {
                case 1:
                case 2:
                case 3:
                {
                    type = MainboardSensorType.Temperature;
                    unit = HardwareUnits.Celsius;
                    return true;
                }
                case 4:
                {
                    type = MainboardSensorType.Voltage;
                    unit = HardwareUnits.Volts;
                    return true;
                }
                case 5:
                {
                    type = MainboardSensorType.Current;
                    unit = HardwareUnits.Amperes;
                    return true;
                }
                case 6:
                {
                    type = MainboardSensorType.Power;
                    unit = HardwareUnits.Watts;
                    return true;
                }
                case 18:
                {
                    type = MainboardSensorType.Fan;
                    unit = HardwareUnits.RevolutionsPerMinute;
                    return true;
                }
                default:
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Decodes standard SDR name encodings into firmware-provided sensor labels.
        /// </summary>
        private static string DecodeName(byte[] data, int offset, int length, int encoding)
        {
            var result = new StringBuilder();

            if (encoding == 0)
            {
                // Interpret the SDR type/length field as a character count for packed encodings.
                result.Append(Encoding.Unicode.GetString(data, offset, length * 2));
            }
            else if (encoding == 1)
            {
                // Expand each BCD-plus nibble into one character, starting with the low nibble of each byte.
                for (int index = 0; index < length; ++index)
                {
                    var value = data[offset + index / 2] >> ((index % 2) * 4);

                    result.Append(BcdCharacters[value & 0x0F]);
                }
            }
            else if (encoding == 2)
            {
                // Unpack consecutive six-bit characters, combining adjacent bytes when a character crosses a boundary.
                for (int index = 0; index < length; ++index)
                {
                    var bitOffset = index * 6;
                    var byteOffset = offset + bitOffset / 8;

                    var shift = bitOffset % 8;
                    var value = data[byteOffset] >> shift;

                    if (shift > 2)
                    {
                        value |= data[byteOffset + 1] << (8 - shift);
                    }

                    result.Append((char)((value & 0x3F) + 0x20));
                }
            }
            else
            {
                // Preserve each eight-bit Latin-1 character directly.
                for (int index = 0; index < length; ++index)
                {
                    result.Append((char)data[offset + index]);
                }
            }

            return new string(result.ToString().Where(character => !char.IsControl(character)).ToArray()).Trim();
        }

        #endregion
    }
}
