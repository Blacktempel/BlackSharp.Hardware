// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text.RegularExpressions;

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Parses platform data into JEP106 manufacturer values.
    /// </summary>
    internal static class JEP106ManufacturerParser
    {
        #region Fields

        /// <summary>
        /// Stores the shared document ID regex state used across component instances.
        /// </summary>
        private static readonly Regex s_documentIDRegex = new(@"\bJEP106[A-Z]{1,3}\b", RegexOptions.Compiled);

        /// <summary>
        /// Stores the shared revision regex state used across component instances.
        /// </summary>
        private static readonly Regex s_revisionRegex = new(
            @"\b(?:January|February|March|April|May|June|July|August|September|October|November|December)\s+\d{4}\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Stores the shared complete as of regex state used across component instances.
        /// </summary>
        private static readonly Regex s_completeAsOfRegex = new(
            @"present\s+list\s+is\s+complete\s+as\s+of\s+(?<revision>(?:January|February|March|April|May|June|July|August|September|October|November|December)\s+\d{1,2},\s+\d{4})",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Stores the shared entry start regex state used across component instances.
        /// </summary>
        private static readonly Regex s_entryStartRegex = new(@"^(?<number>\d{1,3})(?:\s+(?<name>.+))?$", RegexOptions.Compiled);

        /// <summary>
        /// Stores the shared single line entry regex state used across component instances.
        /// </summary>
        private static readonly Regex s_singleLineEntryRegex = new(@"^(?<number>\d{1,3})\s+(?<name>.+?)\s+(?:[01]\s+){8}(?<code>[0-9A-Fa-f]{2})$", RegexOptions.Compiled);

        /// <summary>
        /// Stores the shared whitespace regex state used across component instances.
        /// </summary>
        private static readonly Regex s_whitespaceRegex = new(@"\s+", RegexOptions.Compiled);

        #endregion

        #region Public

        /// <summary>
        /// Processes parse for the JEP106 manufacturer component.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="fallbackDocumentID">The fallback document identifier.</param>
        /// <returns>The value produced by parse.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the object is not in a state that permits this operation.
        /// </exception>
        public static JEP106ManufacturerDocument Parse(string text, string fallbackDocumentID)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException("The PDF text extraction did not return any text.");
            }

            var documentID = FindDocumentID(text, fallbackDocumentID);
            var revision   = FindRevision(text);
            var entries    = ParseEntries(text);

            if (entries.Count == 0)
            {
                throw new InvalidOperationException("No JEP106 manufacturer entries were found in the extracted text.");
            }

            return new JEP106ManufacturerDocument(documentID, revision, entries);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes find document ID for the JEP106 manufacturer component.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="fallbackDocumentID">The fallback document identifier.</param>
        /// <returns>The value produced by find document ID.</returns>
        private static string FindDocumentID(string text, string fallbackDocumentID)
        {
            var match = s_documentIDRegex.Match(text);

            if (match.Success)
            {
                return match.Value.ToUpperInvariant();
            }

            return string.IsNullOrWhiteSpace(fallbackDocumentID)
                 ? "JEP106"
                 : fallbackDocumentID;
        }

        /// <summary>
        /// Processes find revision for the JEP106 manufacturer component.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The value produced by find revision.</returns>
        private static string FindRevision(string text)
        {
            var completeAsOfMatch = s_completeAsOfRegex.Match(text);

            if (completeAsOfMatch.Success)
            {
                return ToTitleCase(completeAsOfMatch.Groups["revision"].Value);
            }

            var coverText    = text.Split(new[] { "JEDEC SOLID STATE TECHNOLOGY ASSOCIATION" }, 2, StringSplitOptions.None)[0];
            var coverMatches = s_revisionRegex.Matches(coverText);

            return coverMatches.Count > 0
                 ? ToTitleCase(coverMatches[coverMatches.Count - 1].Value)
                 : string.Empty;
        }

        /// <summary>
        /// Parses entries.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The parsed entries entries.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the object is not in a state that permits this operation.
        /// </exception>
        private static IReadOnlyList<JEP106ManufacturerEntry> ParseEntries(string text)
        {
            var lines   = NormalizeLines(text);
            var entries = new List<JEP106ManufacturerEntry>();
            int bank    = 0;

            // Walk the normalized PDF lines and parse each recognizable manufacturer-table block.
            for (int index = 0; index < lines.Count;)
            {
                if (!TryReadEntry(lines, index, out var pendingEntry, out var nextIndex))
                {
                    ++index;
                    continue;
                }

                var currentEntry = pendingEntry ?? throw new InvalidOperationException("The parser returned a successful match without an entry.");

                // JEP106 restarts manufacturer numbering at one whenever a new continuation-code bank begins.
                if (currentEntry.Number == 1)
                {
                    ++bank;
                }

                if (bank > 0)
                {
                    entries.Add(new JEP106ManufacturerEntry(bank, currentEntry.Number, currentEntry.Code, currentEntry.Name));
                }

                index = nextIndex;
            }

            // Source documents occasionally repeat table fragments across page boundaries.
            return RemoveDuplicateEntries(entries);
        }

        /// <summary>
        /// Normalizes lines.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The normalized lines entries.</returns>
        private static IReadOnlyList<string> NormalizeLines(string text)
        {
            return text
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace('\r', '\n')
                .Split('\n')
                .Select(line => s_whitespaceRegex.Replace(line.Trim(), " "))
                .Where(line => line.Length > 0)
                .ToArray();
        }

        /// <summary>
        /// Attempts to read entry.
        /// </summary>
        /// <param name="lines">The lines used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="entry">When this method returns, contains the entry result.</param>
        /// <param name="nextIndex">When this method returns, contains the next index result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadEntry(IReadOnlyList<string> lines, int index, out PendingEntry? entry, out int nextIndex)
        {
            // Leave the cursor on the following line when the current pair cannot form a complete JEP106 entry.
            entry     = null;
            nextIndex = index + 1;

            if (TryReadSingleLineEntry(lines[index], out entry))
            {
                nextIndex = index + 1;

                return true;
            }

            var match = s_entryStartRegex.Match(lines[index]);

            if (!match.Success)
            {
                return false;
            }

            var number = int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture);

            if (number < 1 || number > 126)
            {
                return false;
            }

            var nameParts = new List<string>();

            if (match.Groups["name"].Success && !string.IsNullOrWhiteSpace(match.Groups["name"].Value))
            {
                nameParts.Add(match.Groups["name"].Value.Trim());
            }

            int cursor = index + 1;

            // Advance through heading and noise lines until the bit-header row begins.
            while (cursor < lines.Count && !IsBitLine(lines[cursor]))
            {
                if (IsLikelyNewEntryStart(lines[cursor]))
                {
                    return false;
                }

                if (IsHexCodeLine(lines[cursor]))
                {
                    return false;
                }

                nameParts.Add(lines[cursor]);
                ++cursor;

                if (nameParts.Count > 4)
                {
                    return false;
                }
            }

            if (nameParts.Count == 0 || !TrySkipBitLines(lines, ref cursor))
            {
                return false;
            }

            if (cursor >= lines.Count || !IsHexCodeLine(lines[cursor]))
            {
                return false;
            }

            entry = new PendingEntry(
                number,
                byte.Parse(lines[cursor], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                NormalizeName(string.Join(" ", nameParts)));

            nextIndex = cursor + 1;

            return true;
        }

        /// <summary>
        /// Attempts to read single line entry.
        /// </summary>
        /// <param name="line">The line used by the operation.</param>
        /// <param name="entry">When this method returns, contains the entry result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSingleLineEntry(string line, out PendingEntry? entry)
        {
            entry = null;

            var match = s_singleLineEntryRegex.Match(line);

            if (!match.Success)
            {
                return false;
            }

            var number = int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture);

            if (number < 1 || number > 126)
            {
                return false;
            }

            entry = new PendingEntry(
                number,
                byte.Parse(match.Groups["code"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                NormalizeName(match.Groups["name"].Value));

            return true;
        }

        /// <summary>
        /// Attempts to skip bit lines.
        /// </summary>
        /// <param name="lines">The lines used by the operation.</param>
        /// <param name="cursor">The cursor used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TrySkipBitLines(IReadOnlyList<string> lines, ref int cursor)
        {
            for (int bit = 0; bit < 8; ++bit)
            {
                if (cursor >= lines.Count || !IsBitLine(lines[cursor]))
                {
                    return false;
                }

                ++cursor;
            }

            return true;
        }

        /// <summary>
        /// Determines whether likely new entry start.
        /// </summary>
        /// <param name="line">The line used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsLikelyNewEntryStart(string line)
        {
            var match = s_entryStartRegex.Match(line);

            if (!match.Success)
            {
                return false;
            }

            var number = int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture);

            return number >= 1 && number <= 126 && match.Groups["name"].Success;
        }

        /// <summary>
        /// Determines whether bit line.
        /// </summary>
        /// <param name="line">The line used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsBitLine(string line)
        {
            return line.Length == 1 && (line[0] == '0' || line[0] == '1');
        }

        /// <summary>
        /// Determines whether hex code line.
        /// </summary>
        /// <param name="line">The line used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsHexCodeLine(string line)
        {
            return line.Length == 2
                && Uri.IsHexDigit(line[0])
                && Uri.IsHexDigit(line[1]);
        }

        /// <summary>
        /// Normalizes name.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The normalized name value.</returns>
        private static string NormalizeName(string name)
        {
            return s_whitespaceRegex.Replace(name.Trim(), " ");
        }

        /// <summary>
        /// Processes to title case for the JEP106 manufacturer component.
        /// </summary>
        /// <param name="value">The value to use for to title case.</param>
        /// <returns>The value produced by to title case.</returns>
        private static string ToTitleCase(string value)
        {
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.ToLowerInvariant());
        }

        /// <summary>
        /// Removes duplicate entries.
        /// </summary>
        /// <param name="entries">The entries used by the operation.</param>
        /// <returns>The remove duplicate entries entries.</returns>
        private static IReadOnlyList<JEP106ManufacturerEntry> RemoveDuplicateEntries(IEnumerable<JEP106ManufacturerEntry> entries)
        {
            var result = new List<JEP106ManufacturerEntry>();
            var seen   = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Validate every parsed entry for duplicate codes and malformed manufacturer names.
            foreach (var entry in entries)
            {
                var key = entry.Bank.ToString(CultureInfo.InvariantCulture) +
                    ":" +
                    entry.Code.ToString("X2", CultureInfo.InvariantCulture);

                if (seen.Add(key))
                {
                    result.Add(entry);
                }
            }

            return result;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the pending entry implementation used by the hardware monitoring system.
        /// </summary>
        sealed class PendingEntry
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="PendingEntry"/> class.
            /// </summary>
            /// <param name="number">The processor number within its group.</param>
            /// <param name="code">The code used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            public PendingEntry(int number, byte code, string name)
            {
                Number = number;
                Code   = code;
                Name   = name;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the number.
            /// </summary>
            public int Number { get; }

            /// <summary>
            /// Gets the code.
            /// </summary>
            public byte Code { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            #endregion
        }

        #endregion
    }
}
