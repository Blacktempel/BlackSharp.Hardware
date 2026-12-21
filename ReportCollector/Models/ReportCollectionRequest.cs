// SPDX-License-Identifier: MPL-2.0

namespace ReportCollector.Models
{
    /// <summary>
    /// Stores the hardware selection and identity options for one report.
    /// </summary>
    internal sealed class ReportCollectionRequest
    {
        #region Constructor

        /// <summary>
        /// Creates a report request for the selected hardware.
        /// </summary>
        /// <param name="categories">The hardware categories to collect.</param>
        /// <param name="includeComputerName">Whether to include the computer name.</param>
        /// <param name="includeUserName">Whether to include the user name.</param>
        /// <exception cref="ArgumentOutOfRangeException">No category is selected, or the selection contains an unknown category.</exception>
        internal ReportCollectionRequest(ReportHardwareCategories categories, bool includeComputerName, bool includeUserName)
        {
            if (categories == ReportHardwareCategories.None || (categories & ~ReportHardwareCategories.All) != ReportHardwareCategories.None)
            {
                throw new ArgumentOutOfRangeException(nameof(categories));
            }

            Categories          = categories;
            IncludeComputerName = includeComputerName;
            IncludeUserName     = includeUserName;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the selected hardware categories.
        /// </summary>
        internal ReportHardwareCategories Categories { get; }

        /// <summary>
        /// Gets whether the report includes the computer name.
        /// </summary>
        internal bool IncludeComputerName { get; }

        /// <summary>
        /// Gets whether the report includes the user name.
        /// </summary>
        internal bool IncludeUserName { get; }

        #endregion

        #region Internal

        /// <summary>
        /// Checks whether the selection includes any category from the supplied mask.
        /// </summary>
        /// <param name="categories">The categories to check.</param>
        /// <returns>Whether any of the supplied categories are selected.</returns>
        internal bool IncludesAny(ReportHardwareCategories categories)
        {
            return (Categories & categories) != ReportHardwareCategories.None;
        }

        #endregion
    }
}
