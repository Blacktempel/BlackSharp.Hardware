// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Models;

namespace BlackSharp.Hardware.Battery.Utilities
{
    /// <summary>
    /// Provides the battery value decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class BatteryValueDecoder
    {
        #region Public

        /// <summary>
        /// Processes decode chemistry for the battery value decoder component.
        /// </summary>
        /// <param name="chemistry">The chemistry used by the operation.</param>
        /// <returns>The value produced by decode chemistry.</returns>
        public static BatteryChemistry DecodeChemistry(IReadOnlyList<byte> chemistry)
        {
            // Firmware chemistry identifiers are four-byte ASCII codes and are case-sensitive by specification.
            if (EqualsAscii(chemistry, "PbAc"))
            {
                return BatteryChemistry.LeadAcid;
            }

            if (EqualsAscii(chemistry, "LION") || EqualsAscii(chemistry, "Li-I"))
            {
                return BatteryChemistry.LithiumIon;
            }

            if (EqualsAscii(chemistry, "NiCd"))
            {
                return BatteryChemistry.NickelCadmium;
            }

            if (EqualsAscii(chemistry, "NiMH"))
            {
                return BatteryChemistry.NickelMetalHydride;
            }

            if (EqualsAscii(chemistry, "NiZn"))
            {
                return BatteryChemistry.NickelZinc;
            }

            if (EqualsAscii(chemistry, "RAM\0"))
            {
                return BatteryChemistry.AlkalineManganese;
            }

            // Preserve unrecognized vendor codes as Unknown; FormatChemistryCode still exposes their raw text in
            // diagnostics without guessing a chemistry family.
            return BatteryChemistry.Unknown;
        }

        /// <summary>
        /// Processes decode degradation level for the battery value decoder component.
        /// </summary>
        /// <param name="designedCapacityMilliwattHours">
        /// The designed capacity milliwatt hours used by the operation.
        /// </param>
        /// <param name="fullChargedCapacityMilliwattHours">
        /// The full charged capacity milliwatt hours used by the operation.
        /// </param>
        /// <returns>The value produced by decode degradation level.</returns>
        public static double? DecodeDegradationLevel(
            uint designedCapacityMilliwattHours,
            uint fullChargedCapacityMilliwattHours)
        {
            if (designedCapacityMilliwattHours == 0
             || designedCapacityMilliwattHours    == BatteryNativeMethods.BatteryUnknownCapacity
             || fullChargedCapacityMilliwattHours == BatteryNativeMethods.BatteryUnknownCapacity)
            {
                return null;
            }

            return 100.0 -
                (fullChargedCapacityMilliwattHours * 100.0 / designedCapacityMilliwattHours);
        }

        /// <summary>
        /// Formats chemistry.
        /// </summary>
        /// <param name="chemistry">The chemistry used by the operation.</param>
        /// <returns>The formatted chemistry text.</returns>
        public static string FormatChemistry(BatteryChemistry chemistry)
        {
            // Map protocol enum names to the conventional labels shown in reports and the UI.
            switch (chemistry)
            {
                case BatteryChemistry.LeadAcid:
                    return "Lead Acid";
                case BatteryChemistry.NickelCadmium:
                    return "Nickel-Cadmium";
                case BatteryChemistry.NickelMetalHydride:
                    return "Nickel-Metal Hydride";
                case BatteryChemistry.LithiumIon:
                    return "Lithium Ion";
                case BatteryChemistry.NickelZinc:
                    return "Nickel-Zinc";
                case BatteryChemistry.AlkalineManganese:
                    return "Rechargeable Alkaline-Manganese";
                default:
                    return "Unknown";
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Formats chemistry code.
        /// </summary>
        /// <param name="chemistry">The chemistry used by the operation.</param>
        /// <returns>The formatted chemistry code text.</returns>
        internal static string FormatChemistryCode(IReadOnlyList<byte> chemistry)
        {
            if (chemistry == null || chemistry.Count == 0)
            {
                return string.Empty;
            }

            var characters = new char[chemistry.Count];

            // Decode the fixed-width firmware chemistry bytes while sanitizing values outside printable ASCII.
            for (int index = 0; index < chemistry.Count; ++index)
            {
                byte value = chemistry[index];

                // Replace control and non-ASCII bytes with terminators so malformed firmware data cannot leak
                // unreadable characters into reports.
                characters[index] = value < 32 || value > 126
                    ? '\0'
                    : (char)value;
            }

            return new string(characters).TrimEnd('\0', ' ');
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes equals ascii for the battery value decoder component.
        /// </summary>
        /// <param name="value">The value to use for equals ascii.</param>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool EqualsAscii(IReadOnlyList<byte> value, string text)
        {
            if (value == null || text == null || value.Count != text.Length)
            {
                return false;
            }

            for (int index = 0; index < text.Length; ++index)
            {
                if (value[index] != (byte)text[index])
                {
                    return false;
                }
            }

            return true;
        }

        #endregion
    }
}
