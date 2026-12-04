// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Models;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.CPU.Tests.Resources
{
    /// <summary>
    /// Verifies the behavior of CPU resource.
    /// </summary>
    [TestClass]
    public sealed class CPUResourceTests
    {
        #region Fields

        /// <summary>
        /// Defines the fixed resource name value used by this component.
        /// </summary>
        const string ResourceName = "BlackSharp.Hardware.CPU.Resources.IntelCPUArchitectureMappings.csv";

        #endregion

        #region Public

        /// <summary>
        /// Verifies that CPU architecture database is embedded and compact.
        /// </summary>
        [TestMethod]
        public void CPUArchitectureDatabaseIsEmbeddedAndCompact()
        {
            // Arrange
            var assembly = typeof(CPUIdentity).Assembly;

            // Act and assert
            CollectionAssert.Contains(assembly.GetManifestResourceNames(), ResourceName);

            using (var stream = assembly.GetManifestResourceStream(ResourceName))
            {
                Assert.IsNotNull(stream);

                Assert.IsTrue(stream.Length > 2000);
                Assert.IsTrue(stream.Length < 20000);

                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    var text = reader.ReadToEnd();

                    StringAssert.StartsWith(text, "# CPU architecture and platform mapping");

                    StringAssert.Contains(text, "000206AX;*;Sandy Bridge;LGA1155"  );
                    StringAssert.Contains(text, "0009067X;0x03;Alder Lake;LGA1700" );
                    StringAssert.Contains(text, "0009067X;0x04;Raptor Lake;LGA1700");

                    Assert.IsFalse(text.Contains("TDP="));
                    Assert.IsFalse(text.Contains("TCM="));
                }
            }
        }

        /// <summary>
        /// Verifies that every architecture mapping has A valid unambiguous key.
        /// </summary>
        [TestMethod]
        public void EveryArchitectureMappingHasAValidUnambiguousKey()
        {
            // Act
            var rows = ReadMappings();

            // Assert
            Assert.AreEqual(132       , rows.Count                                                                                                          );
            Assert.AreEqual(rows.Count, rows.Select(row => $"{row.Pattern.ToUpperInvariant()};{row.PlatformMaskText.ToUpperInvariant()}").Distinct().Count());

            // Validate the key format and architecture metadata of every parsed mapping row.
            foreach (var row in rows)
            {
                Assert.AreEqual(8, row.Pattern.Length, row.Pattern);

                Assert.IsTrue(row.Pattern.All(character => Uri.IsHexDigit(character) || character == 'x' || character == 'X' || character == '?' || character == '*'), row.Pattern         );
                Assert.IsTrue(row.PlatformMaskText == "*" || TryParseMask(row.PlatformMaskText, out _)                                                               , row.PlatformMaskText);

                Assert.IsFalse(string.IsNullOrWhiteSpace(row.Microarchitecture));
                Assert.IsFalse(string.IsNullOrWhiteSpace(row.Platforms));
            }

            // Compare every mapping pair to ensure overlapping patterns cannot resolve ambiguously.
            for (int first = 0; first < rows.Count; ++first)
            {
                // Compare the current row with each later row exactly once.
                for (var second = first + 1; second < rows.Count; ++second)
                {
                    if (Specificity(rows[first].Pattern) == Specificity(rows[second].Pattern)
                     && PatternsOverlap(rows[first].Pattern, rows[second].Pattern)
                     && PlatformMasksOverlap(rows[first].PlatformMaskText, rows[second].PlatformMaskText))
                    {
                        Assert.AreEqual(rows[first].Microarchitecture, rows[second].Microarchitecture, $"Rows {rows[first].LineNumber} and {rows[second].LineNumber}");
                        Assert.AreEqual(rows[first].Platforms        , rows[second].Platforms        , $"Rows {rows[first].LineNumber} and {rows[second].LineNumber}");
                    }
                }
            }
        }

        /// <summary>
        /// Verifies that current architecture families remain represented.
        /// </summary>
        [TestMethod]
        public void CurrentArchitectureFamiliesRemainRepresented()
        {
            // Act
            var rows = ReadMappings();

            // Assert
            AssertMapping(rows, "000A06DX", "Granite Rapids"   );
            AssertMapping(rows, "000A06FX", "Sierra Forest"    );
            AssertMapping(rows, "000B06DX", "Lunar Lake"       );
            AssertMapping(rows, "000C066X", "Arrow Lake"       );
            AssertMapping(rows, "000C06CX", "Panther Lake"     );
            AssertMapping(rows, "000D06DX", "Clearwater Forest");
            AssertMapping(rows, "00300F1X", "Nova Lake"        );
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that read mappings.
        /// </summary>
        /// <returns>The mappings entries read from the underlying device or platform.</returns>
        private static List<MappingRow> ReadMappings()
        {
            var assembly = typeof(CPUIdentity).Assembly;

            using (var stream = assembly.GetManifestResourceStream(ResourceName))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                var result     = new List<MappingRow>();
                int lineNumber = 0;
                string line;

                // Parse every non-comment architecture mapping line from the embedded resource.
                while ((line = reader.ReadLine()) != null)
                {
                    ++lineNumber;
                    line = line.Trim();

                    if (line.Length == 0 || line[0] == '#' || string.Equals(line, "END", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var fields = line.Split(new[] { ';' }, 4);

                    Assert.AreEqual(4, fields.Length, $"Line {lineNumber}");

                    result.Add(new MappingRow(lineNumber, fields[0].Trim(), fields[1].Trim(), fields[2].Trim(), fields[3].Trim()));
                }

                return result;
            }
        }

        /// <summary>
        /// Asserts mapping.
        /// </summary>
        /// <param name="rows">The rows used by the operation.</param>
        /// <param name="pattern">The pattern used by the operation.</param>
        /// <param name="microarchitecture">The microarchitecture used by the operation.</param>
        private static void AssertMapping(IReadOnlyList<MappingRow> rows, string pattern, string microarchitecture)
        {
            Assert.IsTrue(rows.Any(row => string.Equals(row.Pattern, pattern, StringComparison.OrdinalIgnoreCase) && string.Equals(row.Microarchitecture, microarchitecture, StringComparison.Ordinal)), pattern);
        }

        /// <summary>
        /// Verifies that patterns overlap.
        /// </summary>
        /// <param name="first">The first used by the operation.</param>
        /// <param name="second">The second used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool PatternsOverlap(string first, string second)
        {
            // Compare each fixed nibble in the pattern with the corresponding input nibble.
            for (int index = 0; index < first.Length; ++index)
            {
                var left  = char.ToUpperInvariant(first[index]);
                var right = char.ToUpperInvariant(second[index]);

                if (!IsWildcard(left) && !IsWildcard(right) && left != right)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Verifies that platform masks overlap.
        /// </summary>
        /// <param name="first">The first used by the operation.</param>
        /// <param name="second">The second used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool PlatformMasksOverlap(string first, string second)
        {
            var firstMask  = first == "*" ? byte.MaxValue : ParseMask(first);
            var secondMask = second == "*" ? byte.MaxValue : ParseMask(second);

            return (firstMask & secondMask) != 0;
        }

        /// <summary>
        /// Verifies that specificity.
        /// </summary>
        /// <param name="pattern">The pattern used by the operation.</param>
        /// <returns>The number of fixed characters in the pattern.</returns>
        private static int Specificity(string pattern)
        {
            return pattern.Count(character => !IsWildcard(char.ToUpperInvariant(character)));
        }

        /// <summary>
        /// Verifies that is wildcard.
        /// </summary>
        /// <param name="character">The character used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsWildcard(char character)
        {
            return character == 'X' || character == '?' || character == '*';
        }

        /// <summary>
        /// Verifies that parse mask.
        /// </summary>
        /// <param name="value">The value to use for parse mask.</param>
        /// <returns>The parsed mask value.</returns>
        private static byte ParseMask(string value)
        {
            Assert.IsTrue(TryParseMask(value, out var result), value);

            return result;
        }

        /// <summary>
        /// Verifies that try parse mask.
        /// </summary>
        /// <param name="value">The value to use for try parse mask.</param>
        /// <param name="result">When this method returns, contains the result result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseMask(string value, out byte result)
        {
            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                return byte.TryParse(value.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result);
            }

            return byte.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the mapping row implementation used by the hardware monitoring system.
        /// </summary>
        sealed class MappingRow
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MappingRow"/> class.
            /// </summary>
            /// <param name="lineNumber">The line number used by the operation.</param>
            /// <param name="pattern">The pattern used by the operation.</param>
            /// <param name="platformMaskText">The platform mask text used by the operation.</param>
            /// <param name="microarchitecture">The microarchitecture used by the operation.</param>
            /// <param name="platforms">The platforms used by the operation.</param>
            public MappingRow(int lineNumber, string pattern, string platformMaskText, string microarchitecture, string platforms)
            {
                LineNumber        = lineNumber;
                Pattern           = pattern;
                PlatformMaskText  = platformMaskText;
                Microarchitecture = microarchitecture;
                Platforms         = platforms;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the line number.
            /// </summary>
            public int LineNumber { get; }

            /// <summary>
            /// Gets the pattern.
            /// </summary>
            public string Pattern { get; }

            /// <summary>
            /// Gets the platform mask text.
            /// </summary>
            public string PlatformMaskText { get; }

            /// <summary>
            /// Gets the microarchitecture.
            /// </summary>
            public string Microarchitecture { get; }

            /// <summary>
            /// Gets the platforms.
            /// </summary>
            public string Platforms { get; }

            #endregion
        }

        #endregion
    }
}
