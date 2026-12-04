// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Resources;

namespace BlackSharp.Hardware.Display.Localization
{
    /// <summary>
    /// Provides the display text translation implementation used by the hardware monitoring system.
    /// </summary>
    public static class DisplayTextTranslation
    {
        #region Fields

        /// <summary>
        /// Stores the shared resource manager state used across component instances.
        /// </summary>
        private static readonly ResourceManager s_resourceManager = new("BlackSharp.Hardware.Display.Resources.DisplayTexts", typeof(DisplayTextTranslation).Assembly);

        #endregion

        #region Public

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The requested text.</returns>
        public static string GetText(DisplayTextKey key)
        {
            var culture     = HardwareLocalization.Culture ?? CultureInfo.CurrentUICulture;
            var resourceKey = key.ToString();

            return s_resourceManager.GetStringOrKey(resourceKey, culture);
        }

        /// <summary>
        /// Retrieves invariant text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The requested invariant text.</returns>
        public static string GetInvariantText(DisplayTextKey key)
        {
            var resourceKey = key.ToString();

            return s_resourceManager.GetStringOrKey(resourceKey, CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
