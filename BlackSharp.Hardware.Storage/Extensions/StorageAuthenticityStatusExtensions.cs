// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Smart;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Extensions
{
    /// <summary>
    /// Classifies storage authenticity findings and converts their invariant telemetry values.
    /// </summary>
    public static class StorageAuthenticityStatusExtensions
    {
        #region Public

        /// <summary>
        /// Checks whether the status reports evidence of a possible counterfeit.
        /// </summary>
        /// <param name="status">The authenticity finding.</param>
        /// <returns>Whether the finding is a warning.</returns>
        public static bool IsWarning(this StorageAuthenticityStatus status)
        {
            return status is StorageAuthenticityStatus.ControllerMismatch
                          or StorageAuthenticityStatus.IdentityMismatch
                          or StorageAuthenticityStatus.KnownFirmware;
        }

        /// <summary>
        /// Converts an authenticity finding to its invariant numeric telemetry value.
        /// </summary>
        /// <param name="status">The authenticity finding.</param>
        /// <returns>The numeric value as a string.</returns>
        public static string ToRawValue(this StorageAuthenticityStatus status)
        {
            return ((int)status).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Reads a recognized authenticity finding from its invariant numeric telemetry value.
        /// </summary>
        /// <param name="rawValue">The numeric value as a string, if available.</param>
        /// <param name="status">The parsed finding, or <see cref="StorageAuthenticityStatus.Unavailable"/> on failure.</param>
        /// <returns>Whether the value is a recognized authenticity finding.</returns>
        public static bool TryParseRawValue(string rawValue, out StorageAuthenticityStatus status)
        {
            status = StorageAuthenticityStatus.Unavailable;

            if (!int.TryParse(rawValue, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
             || !Enum.IsDefined(typeof(StorageAuthenticityStatus), value)
             || !string.Equals(value.ToString(CultureInfo.InvariantCulture), rawValue, StringComparison.Ordinal))
            {
                return false;
            }

            status = (StorageAuthenticityStatus)value;
            return true;
        }

        #endregion
    }
}
