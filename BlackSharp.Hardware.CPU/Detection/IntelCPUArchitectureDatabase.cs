// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Models;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.CPU.Detection
{
    /// <summary>
    /// Provides the Intel CPU architecture database implementation used by the hardware monitoring system.
    /// </summary>
    static class IntelCPUArchitectureDatabase
    {
        #region Fields

        /// <summary>
        /// Defines the fixed resource name value used by this component.
        /// </summary>
        private const string ResourceName = "BlackSharp.Hardware.CPU.Resources.IntelCPUArchitectureMappings.csv";

        /// <summary>
        /// Stores the known entries entries used by this component.
        /// </summary>
        private static readonly Lazy<IReadOnlyList<Entry>> s_entries = new(LoadEntries, true);

        #endregion

        #region Public

        /// <summary>
        /// Processes find for the Intel CPU architecture database component.
        /// </summary>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="platformID">The platform identifier.</param>
        /// <returns>The value produced by find.</returns>
        public static CPUModelInformation Find(uint signature, int platformID)
        {
            Entry best      = null;
            var   bestScore = int.MinValue;

            // The resource intentionally contains broad wildcard rows as fallbacks. Score every matching row so a
            // later generic entry cannot displace a more precise signature or platform-specific mapping.
            foreach (var entry in s_entries.Value)
            {
                if (!MatchesPattern(entry.SignaturePattern, signature))
                {
                    continue;
                }

                var score = SignatureSpecificity(entry.SignaturePattern) * 16;

                if (!entry.MatchesPlatformID(platformID))
                {
                    continue;
                }

                if (!entry.AnyPlatformID)
                {
                    // Platform-specific matches win over an equally precise signature that accepts every platform.
                    score += 8;
                }

                if (score > bestScore)
                {
                    best      = entry;
                    bestScore = score;
                }
            }

            return best == null
                 ? null
                 : new CPUModelInformation(best.Microarchitecture, best.Platforms);
        }

        #endregion

        #region Private

        /// <summary>
        /// Loads entries.
        /// </summary>
        /// <returns>The load entries entries.</returns>
        private static IReadOnlyList<Entry> LoadEntries()
        {
            // Build the complete lookup in temporary state before publishing it to concurrent readers.
            var result = new List<Entry>();

            using (var stream = typeof(IntelCPUArchitectureDatabase).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                {
                    return result;
                }

                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    string line;

                    // Parse every non-comment database record into a validated architecture pattern.
                    while ((line = reader.ReadLine()) != null)
                    {
                        line = line.Trim();

                        if (line.Length == 0 || line[0] == '#')
                        {
                            continue;
                        }

                        var fields = line.Split(new[] { ';' }, 4);

                        if (fields.Length != 4
                         || !IsSignaturePattern(fields[0])
                         || !TryParsePlatformMask(fields[1], out var platformMask)
                         || string.IsNullOrWhiteSpace(fields[2])
                         || string.IsNullOrWhiteSpace(fields[3]))
                        {
                            continue;
                        }

                        result.Add(new Entry(fields[0].Trim(), platformMask, fields[2].Trim(), fields[3].Trim()));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Determines whether signature pattern.
        /// </summary>
        /// <param name="value">The value to use for is signature pattern.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSignaturePattern(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 8)
            {
                return false;
            }

            // Each character represents one hexadecimal signature nibble; the four wildcard spellings are accepted.
            foreach (var character in value)
            {
                if (!Uri.IsHexDigit(character) && character != 'x' && character != 'X' && character != '?' && character != '*')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Processes matches pattern for the Intel CPU architecture database component.
        /// </summary>
        /// <param name="pattern">The pattern used by the operation.</param>
        /// <param name="value">The value to use for matches pattern.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchesPattern(string pattern, uint value)
        {
            // Fixed-width formatting keeps every pattern character aligned with the corresponding CPUID nibble.
            var text = value.ToString("X8", CultureInfo.InvariantCulture);

            // Compare each significant pattern nibble while allowing the documented wildcard characters.
            for (int index = 0; index < pattern.Length; ++index)
            {
                var expected = pattern[index];

                if (expected == 'x' || expected == 'X' || expected == '?' || expected == '*')
                {
                    continue;
                }

                if (char.ToUpperInvariant(expected) != text[index])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Processes signature specificity for the Intel CPU architecture database component.
        /// </summary>
        /// <param name="pattern">The pattern used by the operation.</param>
        /// <returns>The value produced by signature specificity.</returns>
        private static int SignatureSpecificity(string pattern)
        {
            return pattern.Count(character => character != 'x' && character != 'X' && character != '?' && character != '*');
        }

        /// <summary>
        /// Attempts to parse platform mask.
        /// </summary>
        /// <param name="value">The value to use for try parse platform mask.</param>
        /// <param name="platformMask">When this method returns, contains the platform mask result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParsePlatformMask(string value, out byte? platformMask)
        {
            value = (value ?? string.Empty).Trim();

            if (value == "*")
            {
                // A wildcard is represented by null so it matches every platform-mask value.
                platformMask = null;

                return true;
            }

            // Database entries accept explicit hexadecimal masks as well as ordinary decimal bytes.
            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
             && byte.TryParse(value.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hexadecimal))
            {
                platformMask = hexadecimal;

                return true;
            }

            if (byte.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var decimalValue))
            {
                platformMask = decimalValue;

                return true;
            }

            platformMask = null;

            return false;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the entry implementation used by the hardware monitoring system.
        /// </summary>
        sealed class Entry
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="Entry"/> class.
            /// </summary>
            /// <param name="signaturePattern">The signature pattern used by the operation.</param>
            /// <param name="platformMask">The platform mask used by the operation.</param>
            /// <param name="microarchitecture">The microarchitecture used by the operation.</param>
            /// <param name="platforms">The platforms used by the operation.</param>
            public Entry(string signaturePattern, byte? platformMask, string microarchitecture, string platforms)
            {
                SignaturePattern  = signaturePattern;
                PlatformMask      = platformMask;
                Microarchitecture = microarchitecture ?? string.Empty;
                Platforms         = platforms         ?? string.Empty;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the signature pattern.
            /// </summary>
            public string SignaturePattern { get; }

            /// <summary>
            /// Gets the platform mask.
            /// </summary>
            public byte? PlatformMask { get; }

            /// <summary>
            /// Gets the any platform identifier.
            /// </summary>
            public bool AnyPlatformID => !PlatformMask.HasValue;

            /// <summary>
            /// Gets the microarchitecture.
            /// </summary>
            public string Microarchitecture { get; }

            /// <summary>
            /// Gets the platforms.
            /// </summary>
            public string Platforms { get; }

            #endregion

            #region Public

            /// <summary>
            /// Processes matches platform ID for the entry component.
            /// </summary>
            /// <param name="platformID">The platform identifier.</param>
            /// <returns>
            /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
            /// </returns>
            public bool MatchesPlatformID(int platformID)
            {
                return AnyPlatformID
                    || (platformID >= 0 && platformID <= 7 && (PlatformMask.Value & (1 << platformID)) != 0);
            }

            #endregion
        }

        #endregion
    }
}
