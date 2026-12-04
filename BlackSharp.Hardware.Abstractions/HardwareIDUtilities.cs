// SPDX-License-Identifier: MPL-2.0

using System.Text;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Provides helpers for creating stable hardware ID segments.
    /// </summary>
    public static class HardwareIDUtilities
    {
        #region Fields

        /// <summary>
        /// Defines the fixed separator character value used by this component.
        /// </summary>
        public const char   SeparatorCharacter = '/';

        /// <summary>
        /// Defines the fixed separator value used by this component.
        /// </summary>
        public const string Separator          = "/";

        #endregion

        #region Public

        /// <summary>
        /// Combines stable hardware ID segments using the central separator.
        /// </summary>
        /// <param name="segments">The ID segments to combine.</param>
        /// <returns>The combined hardware ID.</returns>
        public static string CombineSegments(params string[] segments)
        {
            return string.Join(Separator, segments ?? Array.Empty<string>());
        }

        /// <summary>
        /// Combines stable hardware ID segments and appends the central separator.
        /// </summary>
        /// <param name="segments">The ID segments to combine.</param>
        /// <returns>The combined hardware ID prefix.</returns>
        public static string CreatePrefix(params string[] segments)
        {
            return CombineSegments(segments) + Separator;
        }

        /// <summary>
        /// Creates a stable hardware ID from a category, protocol name, and platform-specific device path.
        /// </summary>
        /// <param name="category">The top-level hardware category.</param>
        /// <param name="protocol">The protocol name.</param>
        /// <param name="devicePath">The platform-specific device path.</param>
        /// <returns>A stable hardware ID.</returns>
        public static string CreatePathID(string category, string protocol, string devicePath)
        {
            unchecked
            {
                uint hash  = 2166136261;
                var  value = devicePath ?? string.Empty;

                for (int index = 0; index < value.Length; ++index)
                {
                    hash ^= char.ToUpperInvariant(value[index]);
                    hash *= 16777619;
                }

                return CombineSegments(category ?? string.Empty, protocol ?? string.Empty, hash.ToString("X8"));
            }
        }

        /// <summary>
        /// Replaces groups of non-alphanumeric characters with underscores and trims surrounding underscores.
        /// </summary>
        /// <param name="value">The value to sanitize.</param>
        /// <param name="fallbackValue">The value returned when no alphanumeric characters remain.</param>
        /// <returns>A stable hardware ID segment.</returns>
        public static string SanitizeSegment(string value, string fallbackValue = "Value")
        {
            // Retain letters and digits verbatim while replacing separator/control characters with
            // stable ID-safe delimiters, then fall back when no usable content remains.
            fallbackValue ??= string.Empty;

            if (string.IsNullOrWhiteSpace(value))
            {
                return fallbackValue;
            }

            var builder = new StringBuilder(value.Length);

            // Normalize every character into an ID-safe token while collapsing adjacent separators.
            foreach (var character in value)
            {
                if (char.IsLetterOrDigit(character))
                {
                    builder.Append(character);
                }
                else if (builder.Length == 0 || builder[builder.Length - 1] != '_')
                {
                    builder.Append('_');
                }
            }

            var result = builder.ToString().Trim('_');

            return result.Length == 0 ? fallbackValue : result;
        }

        /// <summary>
        /// Replaces characters that are unsuitable for a portable hardware ID path segment with underscores.
        /// </summary>
        /// <param name="value">The value to sanitize.</param>
        /// <returns>A stable hardware ID path segment.</returns>
        public static string SanitizePathSegment(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);

            foreach (var character in value)
            {
                builder.Append(char.IsLetterOrDigit(character) || character == '-' || character == '_' || character == '.' ? character : '_');
            }

            return builder.ToString();
        }

        /// <summary>
        /// Checks whether two device-path representations contain one another, ignoring character casing.
        /// </summary>
        /// <param name="left">The first device-path representation.</param>
        /// <param name="right">The second device-path representation.</param>
        /// <returns>
        /// <see langword="true"/> when both values are present and either one contains the other; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        public static bool DevicePathsMatch(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left)
             || string.IsNullOrWhiteSpace(right))
            {
                return false;
            }

            return left.IndexOf(right, StringComparison.OrdinalIgnoreCase) >= 0
                || right.IndexOf(left, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion
    }
}
