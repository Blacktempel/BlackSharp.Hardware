// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using System.Collections;
using System.Globalization;

namespace ReportCollector.Resources
{
    /// <summary>
    /// Exposes report collector strings as Avalonia resources.
    /// </summary>
    internal sealed class LocalizedTextResources : ResourceDictionary
    {
        #region Constructor

        /// <summary>
        /// Loads text for the current UI culture.
        /// </summary>
        public LocalizedTextResources()
        {
            var manager = ReportStrings.ResourceManager;
            var culture = CultureInfo.CurrentUICulture;
            var neutral = manager.GetResourceSet(CultureInfo.InvariantCulture, true, true);

            SetItems(neutral.Cast<DictionaryEntry>()
                .Where(entry => entry.Value is string)
                .Select(entry => new KeyValuePair<object, object>(entry.Key, manager.GetString((string)entry.Key, culture))));
        }

        #endregion
    }
}
