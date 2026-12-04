// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.Storage.Pnp
{
    /// <summary>
    /// Parses platform data into vendor ID values.
    /// </summary>
    public static class VendorIDParser
    {
        #region Public

        /// <summary>
        /// Attempts to parse.
        /// </summary>
        /// <param name="hardwareID">The hardware ID used by the operation.</param>
        /// <param name="vendorID">When this method returns, contains the vendor ID result.</param>
        /// <param name="deviceID">When this method returns, contains the device ID result.</param>
        /// <param name="revision">When this method returns, contains the revision result.</param>
        /// <param name="isUsbStyle">When this method returns, contains the is USB style result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryParse(string hardwareID, out ushort? vendorID, out ushort? deviceID, out ushort? revision, out bool isUsbStyle)
        {
            vendorID   = null;
            deviceID   = null;
            revision   = null;
            isUsbStyle = false;

            if (string.IsNullOrWhiteSpace(hardwareID))
            {
                return false;
            }

            // PCI and SD identifiers share the VEN/DEV-style pattern used by the common parser.
            if (HasPciPrefix(hardwareID)
             || hardwareID.StartsWith("SD\\VID_", StringComparison.OrdinalIgnoreCase))
            {
                return TryParsePattern(hardwareID, out vendorID, out deviceID, out revision);
            }

            // Preserve the USB distinction because downstream probing applies different transport rules.
            if (hardwareID.StartsWith("USB\\VID_", StringComparison.OrdinalIgnoreCase)
             || hardwareID.StartsWith("USB_TI\\VID_", StringComparison.OrdinalIgnoreCase))
            {
                isUsbStyle = true;

                return TryParsePattern(hardwareID, out vendorID, out deviceID, out revision);
            }

            return false;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Checks for the PCI vendor prefix of a hardware or instance ID.
        /// </summary>
        /// <param name="hardwareID">The hardware or instance ID.</param>
        /// <returns>Whether the ID starts with the PCI vendor prefix.</returns>
        internal static bool HasPciPrefix(string hardwareID)
        {
            return hardwareID?.StartsWith(@"PCI\VEN_", StringComparison.OrdinalIgnoreCase) == true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to parse pattern.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="first">When this method returns, contains the first result.</param>
        /// <param name="second">When this method returns, contains the second result.</param>
        /// <param name="third">When this method returns, contains the third result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParsePattern(string text, out ushort? first, out ushort? second, out ushort? third)
        {
            first  = null;
            second = null;
            third  = null;

            // Hardware IDs encode vendor/device pairs in underscore-delimited hexadecimal fields.
            var firstUnderscore = text.IndexOf('_');

            if (firstUnderscore < 0 || !TryParseHex16(text, firstUnderscore + 1, out first))
            {
                return false;
            }

            var secondUnderscore = text.IndexOf('_', firstUnderscore + 1);

            if (secondUnderscore < 0 || !TryParseHex16(text, secondUnderscore + 1, out second))
            {
                return false;
            }

            var thirdUnderscore = text.IndexOf('_', secondUnderscore + 1);

            if (thirdUnderscore >= 0)
            {
                if (TryParseHex16(text, thirdUnderscore + 1, out var parsed))
                {
                    third = parsed;
                }
            }

            var revIndex = text.IndexOf("&REV_", StringComparison.OrdinalIgnoreCase);

            if (revIndex >= 0)
            {
                // An explicit revision token is more authoritative than an optional third field.
                if (TryParseHex8(text, revIndex + 5, out var rev))
                {
                    third = rev;
                }
            }

            return true;
        }

        /// <summary>
        /// Attempts to parse hex 16.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="startIndex">The start index used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseHex16(string text, int startIndex, out ushort? value)
        {
            value = null;

            if (startIndex < 0 || startIndex + 4 > text.Length)
            {
                return false;
            }

            if (ushort.TryParse(text.Substring(startIndex, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var parsed))
            {
                value = parsed;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Attempts to parse hex 8.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="startIndex">The start index used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseHex8(string text, int startIndex, out ushort? value)
        {
            value = null;

            if (startIndex < 0 || startIndex + 2 > text.Length)
            {
                return false;
            }

            if (byte.TryParse(text.Substring(startIndex, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var parsed))
            {
                value = parsed;

                return true;
            }

            return false;
        }

        #endregion
    }
}
