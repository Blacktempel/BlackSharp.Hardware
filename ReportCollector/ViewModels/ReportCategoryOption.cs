// SPDX-License-Identifier: MPL-2.0

using BlackSharp.MVVM.ComponentModel;
using ReportCollector.Models;

namespace ReportCollector.ViewModels
{
    /// <summary>
    /// Represents a selectable hardware category in the report window.
    /// </summary>
    internal sealed class ReportCategoryOption : ViewModelBase
    {
        #region Constructor

        /// <summary>
        /// Creates a selected option for the given hardware category.
        /// </summary>
        /// <param name="name">The label shown in the report window.</param>
        /// <param name="category">The category included when the option is checked.</param>
        internal ReportCategoryOption(string name, ReportHardwareCategories category)
        {
            Name     = name;
            Category = category;
        }

        #endregion

        #region Fields

        private bool _isSelected = true;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the label shown next to the checkbox.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets or sets whether to include this category in the report.
        /// </summary>
        public bool IsSelected
        {
            get { return _isSelected; }
            set { SetField(ref _isSelected, value); }
        }

        /// <summary>
        /// Gets the selected category flag represented by this option.
        /// </summary>
        internal ReportHardwareCategories Category { get; }

        #endregion
    }
}
