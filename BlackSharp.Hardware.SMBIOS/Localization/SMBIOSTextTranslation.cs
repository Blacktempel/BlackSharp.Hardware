// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SMBIOS.Enums;
using System.Globalization;
using System.Resources;

namespace BlackSharp.Hardware.SMBIOS.Localization
{
    /// <summary>
    /// Provides the SMBIOS text translation implementation used by the hardware monitoring system.
    /// </summary>
    internal static class SMBIOSTextTranslation
    {
        #region Fields

        /// <summary>
        /// Stores the shared resources state used across component instances.
        /// </summary>
        private static readonly ResourceManager s_resources =
            new("BlackSharp.Hardware.SMBIOS.Resources.SMBIOSTexts", typeof(SMBIOSTextTranslation).Assembly);

        #endregion

        #region Public

        /// <summary>
        /// Retrieves invariant text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="formatArguments">The format arguments used by the operation.</param>
        /// <returns>The requested invariant text.</returns>
        public static string GetInvariantText(SMBIOSFieldNameKey key, params object[] formatArguments)
        {
            return GetText(key.ToString(), CultureInfo.InvariantCulture, key.ToString(), formatArguments);
        }

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="formatArguments">The format arguments used by the operation.</param>
        /// <returns>The requested text.</returns>
        public static string GetText(SMBIOSFieldNameKey key, params object[] formatArguments)
        {
            return GetText(key.ToString(), HardwareLocalization.CurrentCulture, key.ToString(), formatArguments);
        }

        /// <summary>
        /// Retrieves invariant text.
        /// </summary>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <returns>The requested invariant text.</returns>
        public static string GetInvariantText(SMBIOSStructureType structureType)
        {
            return GetText(
                GetStructureTypeResourceKey(structureType),
                CultureInfo.InvariantCulture,
                structureType.ToString(),
                Array.Empty<object>());
        }

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <returns>The requested text.</returns>
        public static string GetText(SMBIOSStructureType structureType)
        {
            return GetText(
                GetStructureTypeResourceKey(structureType),
                HardwareLocalization.CurrentCulture,
                structureType.ToString(),
                Array.Empty<object>());
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves structure type resource key.
        /// </summary>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <returns>The requested structure type resource key.</returns>
        private static string GetStructureTypeResourceKey(SMBIOSStructureType structureType)
        {
            return "StructureType" + structureType;
        }

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="resourceKey">The resource key used by the operation.</param>
        /// <param name="culture">The culture used by the operation.</param>
        /// <param name="fallbackText">The fallback text used by the operation.</param>
        /// <param name="formatArguments">The format arguments used by the operation.</param>
        /// <returns>The requested text.</returns>
        private static string GetText(
            string resourceKey,
            CultureInfo culture,
            string fallbackText,
            IReadOnlyList<object> formatArguments)
        {
            var format = s_resources.GetString(resourceKey, culture) ?? fallbackText ?? string.Empty;

            return formatArguments == null || formatArguments.Count == 0
                 ? format
                 : string.Format(culture, format, formatArguments.ToArray());
        }

        #endregion
    }
}
