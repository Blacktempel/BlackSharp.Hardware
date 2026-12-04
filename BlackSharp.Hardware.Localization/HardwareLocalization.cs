// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.Localization
{
    /// <summary>
    /// Provides the runtime culture shared by all hardware translations.
    /// </summary>
    public static class HardwareLocalization
    {
        #region Properties

        /// <summary>
        /// Gets or sets the culture used for hardware translations.
        /// </summary>
        /// <remarks>
        /// A <see langword="null"/> value uses <see cref="CultureInfo.CurrentUICulture"/> at access time.
        /// </remarks>
        public static CultureInfo Culture { get; set; }

        /// <summary>
        /// Gets the culture currently used to resolve hardware texts.
        /// </summary>
        public static CultureInfo CurrentCulture => Culture ?? CultureInfo.CurrentUICulture;

        #endregion
    }
}
