// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Resources;

namespace BlackSharp.Hardware.Memory.Localization
{
    /// <summary>
    /// Resolves memory-specific texts for the shared runtime hardware culture.
    /// </summary>
    public static class MemoryTextTranslation
    {
        #region Fields

        /// <summary>
        /// Stores the shared resource manager state used across component instances.
        /// </summary>
        private static readonly ResourceManager s_resourceManager = new("BlackSharp.Hardware.Memory.Resources.MemoryTexts", typeof(MemoryTextTranslation).Assembly);

        #endregion

        #region Public

        /// <summary>
        /// Retrieves invariant text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The requested invariant text.</returns>
        public static string GetInvariantText(MemoryTextKey key)
        {
            return GetText(key, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The requested text.</returns>
        public static string GetText(MemoryTextKey key)
        {
            return GetText(key, HardwareLocalization.Culture ?? CultureInfo.CurrentUICulture);
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested text.</returns>
        private static string GetText(MemoryTextKey key, CultureInfo culture)
        {
            var resourceKey = key.ToString();

            return s_resourceManager.GetStringOrKey(resourceKey, culture);
        }

        #endregion
    }
}
