// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Threading;
using BlackSharp.UI.Avalonia.Controls;
using ReportCollector.ViewModels;
using System.ComponentModel;

namespace ReportCollector.Views
{
    /// <summary>
    /// Displays hardware report options and collection status.
    /// </summary>
    public sealed partial class ReportWindow : DecoratedWindow
    {
        #region Constructor

        /// <summary>
        /// Loads the report window layout.
        /// </summary>
        public ReportWindow()
        {
            InitializeComponent();

            if (Design.IsDesignMode)
            {
                Design.SetDataContext(this, ReportWindowViewModel.CreateDesignPreview());
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Indicates that closing is waiting for the active collection to finish.
        /// </summary>
        private bool _closeWhenIdle;

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override void OnClosing(WindowClosingEventArgs e)
        {
            base.OnClosing(e);

            if (DataContext is ReportWindowViewModel { IsBusy: true } viewModel)
            {
                // Keep the window alive until the collector releases its hardware session.
                e.Cancel = true;

                if (!_closeWhenIdle)
                {
                    _closeWhenIdle = true;
                    viewModel.PropertyChanged += CloseWhenCollectionStops;
                }

                viewModel.CancelCollection();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Resumes closing once the collection releases the busy state.
        /// </summary>
        /// <param name="sender">The view model that changed state.</param>
        /// <param name="e">The changed property.</param>
        private void CloseWhenCollectionStops(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ReportWindowViewModel.IsBusy)
             && sender is ReportWindowViewModel { IsBusy: false } viewModel)
            {
                viewModel.PropertyChanged -= CloseWhenCollectionStops;

                Dispatcher.UIThread.Post(Close);
            }
        }

        #endregion
    }
}
