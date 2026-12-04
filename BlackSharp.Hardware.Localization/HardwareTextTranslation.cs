// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using System.Globalization;
using System.Resources;

namespace BlackSharp.Hardware.Localization
{
    /// <summary>
    /// Resolves general hardware texts for the active runtime culture.
    /// </summary>
    public static class HardwareTextTranslation
    {
        #region Fields

        /// <summary>
        /// Stores the shared resource manager state used across component instances.
        /// </summary>
        private static readonly ResourceManager s_resourceManager = new("BlackSharp.Hardware.Localization.Resources.HardwareTexts", typeof(HardwareTextTranslation).Assembly);

        #endregion

        #region Public

        /// <summary>
        /// Retrieves boolean.
        /// </summary>
        /// <param name="value">The value to use for get boolean.</param>
        /// <returns>The requested boolean.</returns>
        public static string GetBoolean(bool value)
        {
            return GetText(value ? HardwareTextKey.BooleanTrue : HardwareTextKey.BooleanFalse);
        }

        /// <summary>
        /// Retrieves invariant text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The requested invariant text.</returns>
        public static string GetInvariantText(HardwareTextKey key)
        {
            return GetText(key, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The requested text.</returns>
        public static string GetText(HardwareTextKey key)
        {
            return GetText(key, HardwareLocalization.CurrentCulture);
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested text.</returns>
        private static string GetText(HardwareTextKey key, CultureInfo culture)
        {
            var resourceKey = key.ToString();

            return s_resourceManager.GetStringOrKey(resourceKey, culture);
        }

        #endregion
    }
}
