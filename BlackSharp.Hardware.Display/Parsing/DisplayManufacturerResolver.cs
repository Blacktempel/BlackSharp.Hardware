// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Parsing
{
    /// <summary>
    /// Resolves display manufacturer metadata from the available identifiers.
    /// </summary>
    public static class DisplayManufacturerResolver
    {
        #region Fields

        /// <summary>
        /// Stores the known manufacturers entries used by this component.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> s_manufacturers =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["ACI"] = "ASUS Computer",
                ["ACR"] = "Acer",
                ["AOC"] = "AOC International",
                ["APP"] = "Apple",
                ["AUO"] = "AU Optronics",
                ["AUS"] = "ASUSTek Computer",
                ["BNQ"] = "BenQ",
                ["BOE"] = "BOE Technology",
                ["CMN"] = "Innolux",
                ["DEL"] = "Dell",
                ["EIZ"] = "EIZO",
                ["GBT"] = "GIGABYTE",
                ["GSM"] = "LG Electronics",
                ["HWP"] = "HP",
                ["HPN"] = "HP",
                ["IVO"] = "InfoVision Optoelectronics",
                ["LEN"] = "Lenovo",
                ["LGD"] = "LG Display",
                ["MEI"] = "Panasonic",
                ["MSI"] = "Micro-Star International",
                ["NEC"] = "NEC",
                ["PHL"] = "Philips",
                ["SAM"] = "Samsung",
                ["SEC"] = "Samsung Electronics",
                ["SNY"] = "Sony",
                ["VIZ"] = "VIZIO",
                ["VSC"] = "ViewSonic",
            };

        #endregion

        #region Public

        /// <summary>
        /// Processes resolve for the display manufacturer component.
        /// </summary>
        /// <param name="manufacturerID">The manufacturer identifier.</param>
        /// <returns>The value produced by resolve.</returns>
        public static string Resolve(string manufacturerID)
        {
            if (string.IsNullOrWhiteSpace(manufacturerID))
            {
                return string.Empty;
            }

            return s_manufacturers.TryGetValue(manufacturerID.Trim(), out var name)
                 ? name
                 : manufacturerID.Trim().ToUpperInvariant();
        }

        /// <summary>
        /// Processes decode PNPID for the display manufacturer component.
        /// </summary>
        /// <param name="encodedID">The encoded identifier.</param>
        /// <returns>The value produced by decode PNPID.</returns>
        public static string DecodePNPID(ushort encodedID)
        {
            var characters = new[]
            {
                DecodeCharacter((encodedID >> 10) & 0x1F),
                DecodeCharacter((encodedID >> 5) & 0x1F),
                DecodeCharacter(encodedID & 0x1F),
            };

            return characters.Any(character => character == '?')
                 ? string.Empty
                 : new string(characters);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes decode character for the display manufacturer component.
        /// </summary>
        /// <param name="value">The value to use for decode character.</param>
        /// <returns>The value produced by decode character.</returns>
        private static char DecodeCharacter(int value)
        {
            return value >= 1 && value <= 26 ? (char)('A' + value - 1) : '?';
        }

        #endregion
    }
}
