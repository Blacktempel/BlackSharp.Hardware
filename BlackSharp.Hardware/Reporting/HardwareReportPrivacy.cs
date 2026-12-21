// SPDX-License-Identifier: MPL-2.0

using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.Reporting
{
    /// <summary>
    /// Masks execution identities in diagnostic paths and Windows event XML.
    /// </summary>
    internal static class HardwareReportPrivacy
    {
        #region Fields

        /// <summary>
        /// Recognizes the end of a directory or account name in report text.
        /// </summary>
        private const string NameEnd = @"(?=$|[\s\\/""')\],;:])";

        /// <summary>
        /// Matches common user directory names on Windows, Linux and macOS.
        /// </summary>
        private const string UserDirectoryPrefix = @"(?<prefix>[A-Z]:[\\/](?:Users|Documents and Settings)[\\/]|(?<![\w./])/(?:home|Users)/)";

        /// <summary>
        /// Matches the account directory in a profile path.
        /// </summary>
        private const string ProfileDirectoryName = @"(?:[^\\/\r\n""'<>;,:]+(?=[\\/])|[^\\/\s""'<>;,:]+)";

        /// <summary>
        /// Matches a UNC prefix or the start of a URI authority.
        /// </summary>
        private const string NetworkPathPrefix = @"(?<prefix>\\{2}(?:\?\\UNC\\)?|//)";

        /// <summary>
        /// Matches the separator after a computer name in a network path or URI.
        /// </summary>
        private const string NetworkNameEnd = @"(?=$|[.\\/:\s""')\]])";

        /// <summary>
        /// Matches the qualifier of a Windows account name.
        /// </summary>
        private const string AccountPrefix = @"(?<prefix>(?<![\w./\\])[\w.-]+\\)";

        /// <summary>
        /// Matches the computer field in a Windows event.
        /// </summary>
        private const string EventComputerName = @"(?<opening><Computer(?:\s[^>]*)?>)[^<]*(?<closing></Computer\s*>)";

        /// <summary>
        /// Matches named account fields in Windows event data.
        /// </summary>
        private const string EventAccountName = @"(?<opening><Data\s+Name\s*=\s*(?<quote>[""'])(?:AccountName|SubjectUserName|TargetUserName|UserName|ServiceAccount)\k<quote>\s*>)[^<]*(?<closing></Data\s*>)";

        /// <summary>
        /// Keeps the Windows event field tags with a masked value.
        /// </summary>
        private const string MaskedEventField = "${opening}(hidden)${closing}";

        /// <summary>
        /// Matches names case-insensitively with invariant rules.
        /// </summary>
        private const RegexOptions MatchOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        #endregion

        #region Internal

        /// <summary>
        /// Masks identities in paths, Windows account names and event fields.
        /// </summary>
        /// <param name="text">The formatted report to mask.</param>
        /// <param name="computerName">The local computer name to mask, or <see langword="null"/> to keep it.</param>
        /// <param name="userName">The local account name to mask, or <see langword="null"/> to keep it.</param>
        /// <param name="profilePath">The local user profile path to mask, or <see langword="null"/> to keep it.</param>
        /// <returns>The report with matching identities masked.</returns>
        internal static string MaskIdentities(string text, string computerName, string userName, string profilePath)
        {
            var profileDirectory = profilePath?.TrimEnd('\\', '/');

            if (!string.IsNullOrEmpty(profileDirectory) && profileDirectory.Length > 2)
            {
                var profilePattern = Regex.Escape(profileDirectory.Replace('\\', '/')).Replace("/", @"[\\/]");

                text = Regex.Replace(text, @"(?<![\w])" + profilePattern + NameEnd, "<user-profile>", MatchOptions);
            }

            if (userName != null || profilePath != null)
            {
                text = Regex.Replace(text, UserDirectoryPrefix + ProfileDirectoryName, "${prefix}<user>", MatchOptions);
                text = Regex.Replace(text, EventAccountName, MaskedEventField, MatchOptions);
            }

            if (!string.IsNullOrWhiteSpace(userName))
            {
                var accountName = Regex.Escape(userName);

                text = Regex.Replace(text, AccountPrefix + accountName + NameEnd, "${prefix}<user>", MatchOptions);
            }

            if (!string.IsNullOrWhiteSpace(computerName))
            {
                var hostName = Regex.Escape(computerName);

                text = Regex.Replace(text, NetworkPathPrefix + hostName + NetworkNameEnd, "${prefix}<computer>", MatchOptions);
                text = Regex.Replace(text, @"(?<![\w./\\])" + hostName + @"(?=\\[^\s\\/])", "<computer>", MatchOptions);
                text = Regex.Replace(text, EventComputerName, MaskedEventField, MatchOptions);
            }

            return text;
        }

        #endregion
    }
}
