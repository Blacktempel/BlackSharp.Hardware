// SPDX-License-Identifier: MPL-2.0

using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.Localization
{
    /// <summary>
    /// Resolves hardware sensor names for the current user-interface culture.
    /// </summary>
    public static class SensorNameTranslation
    {
        #region Fields

        /// <summary>
        /// Stores the shared indexed name expression state used across component instances.
        /// </summary>
        private static readonly Regex s_indexedNameExpression = new(@"^(?<prefix>.+?)(?<separator>\s+#?)(?<index>\d+)(?<suffix>(?:\s+.*)?)$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared compact indexed name expression state used across component instances.
        /// </summary>
        private static readonly Regex s_compactIndexedNameExpression = new(@"^(?<prefix>CPU CCD|Core)(?<index>\d+)(?<suffix>.*)$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared resource manager state used across component instances.
        /// </summary>
        private static readonly ResourceManager s_resourceManager = new("BlackSharp.Hardware.Localization.Resources.SensorNames", typeof(SensorNameTranslation).Assembly);

        /// <summary>
        /// Defines the default resource keys for sensor-name text.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> s_resourceKeysByDefaultText =
            CreateResourceKeysByDefaultText();

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the culture used to localize sensor names.
        /// </summary>
        /// <remarks>
        /// A <see langword="null"/> value resolves names using
        /// <see cref="CultureInfo.CurrentUICulture"/> at access time.
        /// </remarks>
        public static CultureInfo Culture
        {
            get => HardwareLocalization.Culture;
            set => HardwareLocalization.Culture = value;
        }

        #endregion

        #region Public

        /// <summary>
        /// Resolves a sensor-name resource for the active culture.
        /// </summary>
        /// <param name="key">The stable sensor-name resource key.</param>
        /// <param name="formatArguments">Optional arguments for a composite resource value.</param>
        /// <returns>The localized and formatted sensor name.</returns>
        public static string GetText(SensorNameKey key, params object[] formatArguments)
        {
            var culture       = HardwareLocalization.CurrentCulture;
            var resourceKey   = key.ToString();
            var localizedText = GetResourceText(resourceKey, culture) ?? resourceKey;

            if (formatArguments == null || formatArguments.Length == 0)
            {
                return localizedText;
            }

            return string.Format(culture, localizedText, formatArguments);
        }

        /// <summary>
        /// Resolves a sensor-name resource using the invariant English culture.
        /// </summary>
        /// <param name="key">The stable sensor-name resource key.</param>
        /// <param name="formatArguments">Optional arguments for a composite resource value.</param>
        /// <returns>The invariant English sensor name.</returns>
        public static string GetInvariantText(SensorNameKey key, params object[] formatArguments)
        {
            var resourceKey   = key.ToString();
            var invariantText = GetResourceText(resourceKey, CultureInfo.InvariantCulture) ?? resourceKey;

            if (formatArguments == null || formatArguments.Length == 0)
            {
                return invariantText;
            }

            return string.Format(CultureInfo.InvariantCulture, invariantText, formatArguments);
        }

        /// <summary>
        /// Resolves a legacy English sensor name for the active culture.
        /// </summary>
        /// <param name="defaultText">The English sensor name.</param>
        /// <returns>The localized sensor name, or <paramref name="defaultText"/> when no resource exists.</returns>
        public static string GetTextByDefaultText(string defaultText)
        {
            if (string.IsNullOrWhiteSpace(defaultText))
            {
                return string.Empty;
            }

            var culture = HardwareLocalization.CurrentCulture;

            if (s_resourceKeysByDefaultText.TryGetValue(defaultText, out var resourceKey))
            {
                return GetResourceText(resourceKey, culture) ?? defaultText;
            }

            return GetIndexedText(defaultText, culture) ?? defaultText;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates resource keys by default text.
        /// </summary>
        /// <returns>The newly created resource keys by default text entries.</returns>
        private static IReadOnlyDictionary<string, string> CreateResourceKeysByDefaultText()
        {
            var resourceKeys = new Dictionary<string, string>(StringComparer.Ordinal);

            var resourceSet = s_resourceManager.GetResourceSet(CultureInfo.InvariantCulture, true, true);

            if (resourceSet == null)
            {
                return resourceKeys;
            }

            // Index every non-empty neutral resource string by its default display text.
            foreach (DictionaryEntry resource in resourceSet)
            {
                if (resource.Key is string key
                 && resource.Value is string defaultText
                 && !string.IsNullOrWhiteSpace(defaultText))
                {
                    resourceKeys[defaultText] = key;
                }
            }

            return resourceKeys;
        }

        /// <summary>
        /// Retrieves indexed text.
        /// </summary>
        /// <param name="defaultText">The default text used by the operation.</param>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested indexed text.</returns>
        private static string GetIndexedText(string defaultText, CultureInfo culture)
        {
            // Split indexed default names into translatable prefix and untouched numeric suffix;
            // accept both spaced ("Fan #1") and compact legacy forms.
            var match = s_indexedNameExpression.Match(defaultText);

            if (!match.Success)
            {
                match = s_compactIndexedNameExpression.Match(defaultText);
            }

            if (!match.Success)
            {
                return null;
            }

            var prefix          = match.Groups["prefix"].Value;
            var suffix          = match.Groups["suffix"].Value;
            var localizedPrefix = GetResourceTextByDefaultText(prefix, culture) ?? prefix;
            var trimmedSuffix   = suffix.Trim();

            var localizedSuffix = string.IsNullOrEmpty(trimmedSuffix)
                ? string.Empty
                : GetResourceTextByDefaultText(trimmedSuffix, culture) ?? trimmedSuffix;

            if (string.Equals(localizedPrefix, prefix, StringComparison.Ordinal)
             && string.Equals(localizedSuffix, trimmedSuffix, StringComparison.Ordinal))
            {
                return null;
            }

            var suffixWhitespaceLength = suffix.Length - suffix.TrimStart().Length;
            var suffixSeparator = suffixWhitespaceLength == 0
                ? string.Empty
                : suffix.Substring(0, suffixWhitespaceLength);

            return localizedPrefix
                 + match.Groups["separator"].Value
                 + match.Groups["index"].Value
                 + suffixSeparator
                 + localizedSuffix;
        }

        /// <summary>
        /// Retrieves resource text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested resource text.</returns>
        private static string GetResourceText(string key, CultureInfo culture)
        {
            return s_resourceManager.GetString(key, culture);
        }

        /// <summary>
        /// Retrieves resource text by default text.
        /// </summary>
        /// <param name="defaultText">The default text used by the operation.</param>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested resource text by default text.</returns>
        private static string GetResourceTextByDefaultText(string defaultText, CultureInfo culture)
        {
            return s_resourceKeysByDefaultText.TryGetValue(defaultText, out var resourceKey)
                 ? GetResourceText(resourceKey, culture)
                 : null;
        }

        #endregion
    }
}
