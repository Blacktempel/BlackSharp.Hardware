// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Localization
{
    /// <summary>
    /// Defines a contract for providing localized or context-specific text based on a key.
    /// </summary>
    public interface ILocalizedTextProvider
    {
        #region Public

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="textKey">The text key used by the operation.</param>
        /// <returns>The requested text.</returns>
        string GetText(string textKey);

        #endregion
    }
}
