// SPDX-License-Identifier: MPL-2.0

using BlackSharp.MVVM.ComponentModel;
using ReportCollector.Models;
using ReportCollector.Services;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using UiText = ReportCollector.Resources.ReportStrings;

namespace ReportCollector.ViewModels
{
    /// <summary>
    /// Manages the hardware selection and runs report collection.
    /// </summary>
    internal sealed class ReportWindowViewModel : ViewModelBase
    {
        #region Constructor

        /// <summary>
        /// Connects the report actions to the collector and the file picker.
        /// </summary>
        /// <param name="collector">The service that collects and saves the selected hardware data.</param>
        /// <param name="filePicker">The service that prompts for a report path.</param>
        internal ReportWindowViewModel(IHardwareReportCollector collector, IReportFilePicker filePicker)
            : this()
        {
            _collector  = collector  ?? throw new ArgumentNullException(nameof(collector));
            _filePicker = filePicker ?? throw new ArgumentNullException(nameof(filePicker));
        }

        /// <summary>
        /// Creates the initially selected hardware categories and their commands.
        /// </summary>
        private ReportWindowViewModel()
        {
            Categories = new ReportCategoryOption[]
            {
                new(UiText.HardwareCategoryACPI,                 ReportHardwareCategories.ACPI                ),
                new(UiText.HardwareCategoryAuxiliaryControllers, ReportHardwareCategories.AuxiliaryControllers),
                new(UiText.HardwareCategoryBattery,              ReportHardwareCategories.Battery             ),
                new(UiText.HardwareCategoryChipset,              ReportHardwareCategories.Chipset             ),
                new(UiText.HardwareCategoryCooler,               ReportHardwareCategories.Cooler              ),
                new(UiText.HardwareCategoryCPU,                  ReportHardwareCategories.CPU                 ),
                new(UiText.HardwareCategoryDisplay,              ReportHardwareCategories.Display             ),
                new(UiText.HardwareCategoryEmbeddedController,   ReportHardwareCategories.EmbeddedController  ),
                new(UiText.HardwareCategoryFirmware,             ReportHardwareCategories.Firmware            ),
                new(UiText.HardwareCategoryGPU,                  ReportHardwareCategories.GPU                 ),
                new(UiText.HardwareCategoryMemory,               ReportHardwareCategories.Memory              ),
                new(UiText.HardwareCategoryNetwork,              ReportHardwareCategories.Network             ),
                new(UiText.HardwareCategoryPowerMonitor,         ReportHardwareCategories.PowerMonitor        ),
                new(UiText.HardwareCategoryPSU,                  ReportHardwareCategories.PSU                 ),
                new(UiText.HardwareCategoryStorage,              ReportHardwareCategories.Storage             ),
                new(UiText.HardwareCategorySuperIO,              ReportHardwareCategories.SuperIO             ),
                new(UiText.HardwareCategoryUPS,                  ReportHardwareCategories.UPS                 ),
                new(UiText.HardwareCategoryOther,                ReportHardwareCategories.Mainboard           ),
            };

            SelectAllCommand    = new ReportCommand(this, CommandKind.SelectAll   );
            ClearAllCommand     = new ReportCommand(this, CommandKind.ClearAll    );
            CreateReportCommand = new ReportCommand(this, CommandKind.CreateReport);
            CancelCommand       = new ReportCommand(this, CommandKind.Cancel      );

            // Watch each checkbox to update the selection summary and enabled commands.
            foreach (var category in Categories)
            {
                category.PropertyChanged += OnCategoryChanged;
            }

            _selectedCategoryCount = Categories.Count;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Collects and saves the selected hardware data.
        /// </summary>
        private readonly IHardwareReportCollector _collector;

        /// <summary>
        /// Prompts for the local destination of a report.
        /// </summary>
        private readonly IReportFilePicker _filePicker;

        /// <summary>
        /// Holds the cancellation source for the active collection.
        /// </summary>
        private CancellationTokenSource _collectionCancellation;

        /// <summary>
        /// Stores the number of enabled hardware categories.
        /// </summary>
        private int _selectedCategoryCount;

        private bool _includeComputerName;
        private bool _includeUserName;
        private bool _isBusy;
        private string _status = UiText.StatusReady;
        private string _savedReportPath;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the hardware checkboxes displayed in the window.
        /// </summary>
        public IReadOnlyList<ReportCategoryOption> Categories { get; }

        /// <summary>
        /// Gets the current selection count for the hardware panel.
        /// </summary>
        public string SelectionSummary => string.Format(
            CultureInfo.CurrentCulture, UiText.SelectionSummaryFormat, _selectedCategoryCount, Categories.Count);

        /// <summary>
        /// Gets or sets whether the report includes the local computer name.
        /// </summary>
        public bool IncludeComputerName
        {
            get { return _includeComputerName; }
            set { SetField(ref _includeComputerName, value); }
        }

        /// <summary>
        /// Gets or sets whether the report includes the local user name.
        /// </summary>
        public bool IncludeUserName
        {
            get { return _includeUserName; }
            set { SetField(ref _includeUserName, value); }
        }

        /// <summary>
        /// Gets whether the user is choosing a destination or collecting a report.
        /// </summary>
        public bool IsBusy
        {
            get { return _isBusy; }
            private set
            {
                if (SetField(ref _isBusy, value))
                {
                    OnPropertyChanged(nameof(CanEdit));
                    CommandsChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// Gets whether the hardware and privacy settings can be edited.
        /// </summary>
        public bool CanEdit => !IsBusy;

        /// <summary>
        /// Gets the latest prompt, progress update or collection result.
        /// </summary>
        public string Status
        {
            get { return _status; }
            private set { SetField(ref _status, value); }
        }

        /// <summary>
        /// Gets the destination of the last successfully completed report.
        /// </summary>
        public string SavedReportPath
        {
            get { return _savedReportPath; }
            private set
            {
                if (SetField(ref _savedReportPath, value))
                {
                    OnPropertyChanged(nameof(HasSavedReport));
                }
            }
        }

        /// <summary>
        /// Gets whether a completed report path is available.
        /// </summary>
        public bool HasSavedReport => !string.IsNullOrEmpty(SavedReportPath);

        /// <summary>
        /// Gets the command that selects every hardware category.
        /// </summary>
        public ICommand SelectAllCommand { get; }

        /// <summary>
        /// Gets the command that clears every hardware category.
        /// </summary>
        public ICommand ClearAllCommand { get; }

        /// <summary>
        /// Gets the command that opens the save dialog and collects a report.
        /// </summary>
        public ICommand CreateReportCommand { get; }

        /// <summary>
        /// Gets the command that requests cancellation of the current collection.
        /// </summary>
        public ICommand CancelCommand { get; }

        #endregion

        #region Internal

        /// <summary>
        /// Creates a window preview that has no collector or file picker.
        /// </summary>
        /// <returns>The initial selection for the designer.</returns>
        internal static ReportWindowViewModel CreateDesignPreview()
        {
            return new ReportWindowViewModel();
        }

        /// <summary>
        /// Signals the active collector to stop and displays its cancellation status.
        /// </summary>
        internal void CancelCollection()
        {
            if (_collectionCancellation == null || _collectionCancellation.IsCancellationRequested)
            {
                return;
            }

            _collectionCancellation.Cancel();

            Status = UiText.StatusCancellingCollection;
            CommandsChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region Private

        /// <summary>
        /// Updates the selected category count and refreshes the report commands.
        /// </summary>
        /// <param name="sender">The category whose state changed.</param>
        /// <param name="e">The changed property.</param>
        private void OnCategoryChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ReportCategoryOption.IsSelected)
             || sender is not ReportCategoryOption category)
            {
                return;
            }

            _selectedCategoryCount += category.IsSelected ? 1 : -1;

            OnPropertyChanged(nameof(SelectionSummary));
            CommandsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Sets every category checkbox to the specified state.
        /// </summary>
        /// <param name="selected">The selection to apply to every category.</param>
        private void SetAllCategories(bool selected)
        {
            // Apply the shared selection to every visible category.
            foreach (var category in Categories)
            {
                category.IsSelected = selected;
            }
        }

        /// <summary>
        /// Combines the flags represented by the checked hardware categories.
        /// </summary>
        /// <returns>The selected report categories.</returns>
        private ReportHardwareCategories GetSelectedCategories()
        {
            var selected = ReportHardwareCategories.None;

            // Combine the hardware flags selected in the report window.
            foreach (var category in Categories)
            {
                if (category.IsSelected)
                {
                    selected |= category.Category;
                }
            }

            return selected;
        }

        /// <summary>
        /// Prompts for the destination and collects the selected hardware data.
        /// </summary>
        /// <returns>A task that completes after displaying the result.</returns>
        private async Task CreateReportAsync()
        {
            if (IsBusy || _selectedCategoryCount == 0)
            {
                return;
            }

            IsBusy = true;
            Status = UiText.StatusChooseReportDestination;

            try
            {
                var reportPath = await _filePicker.PickReportPathAsync();

                if (reportPath == null)
                {
                    Status = UiText.StatusCreationCancelled;

                    return;
                }

                SavedReportPath = null;
                Status          = UiText.StatusCollectingHardware;

                using var cancellation = new CancellationTokenSource();

                _collectionCancellation = cancellation;
                CommandsChanged?.Invoke(this, EventArgs.Empty);

                var request = new ReportCollectionRequest(GetSelectedCategories(), IncludeComputerName, IncludeUserName);

                var progress = new Progress<string>(message =>
                {
                    if (ReferenceEquals(_collectionCancellation, cancellation) && !cancellation.IsCancellationRequested)
                    {
                        Status = message;
                    }
                });

                var outcome = await _collector.CollectAsync(request, reportPath, progress, cancellation.Token);

                SavedReportPath = reportPath;

                Status = outcome == ReportCollectionOutcome.HardwareReport
                    ? UiText.StatusReportSaved
                    : UiText.StatusDiagnosticReportSaved;
            }
            catch (OperationCanceledException) when (_collectionCancellation?.IsCancellationRequested == true)
            {
                Status = UiText.StatusCollectionCancelled;
            }
            catch (Exception exception)
            {
                Status = string.Format(CultureInfo.CurrentCulture, UiText.StatusCreateReportFailedFormat, exception.Message);
            }
            finally
            {
                _collectionCancellation = null;
                IsBusy = false;
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// Signals changes to the enabled report commands.
        /// </summary>
        private event EventHandler CommandsChanged;

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies the action performed by a report command.
        /// </summary>
        private enum CommandKind
        {
            /// <summary>
            /// Selects every category.
            /// </summary>
            SelectAll,

            /// <summary>
            /// Clears every category.
            /// </summary>
            ClearAll,

            /// <summary>
            /// Saves a report using the selected categories.
            /// </summary>
            CreateReport,

            /// <summary>
            /// Requests cancellation of the active report.
            /// </summary>
            Cancel
        }

        /// <summary>
        /// Connects a report command to a single view model action.
        /// </summary>
        private sealed class ReportCommand : ICommand
        {
            #region Constructor

            /// <summary>
            /// Creates a command for the specified report action.
            /// </summary>
            /// <param name="owner">The view model that owns the command state.</param>
            /// <param name="kind">The action to run when the command executes.</param>
            public ReportCommand(ReportWindowViewModel owner, CommandKind kind)
            {
                _owner = owner;
                _kind  = kind;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Owns the command state and report actions.
            /// </summary>
            private readonly ReportWindowViewModel _owner;

            /// <summary>
            /// Selects the report action executed by this command.
            /// </summary>
            private readonly CommandKind _kind;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool CanExecute(object parameter)
            {
                return _kind switch
                {
                    CommandKind.SelectAll    => !_owner.IsBusy && _owner._selectedCategoryCount < _owner.Categories.Count,
                    CommandKind.ClearAll     => !_owner.IsBusy && _owner._selectedCategoryCount > 0,
                    CommandKind.CreateReport => _owner._collector != null && !_owner.IsBusy && _owner._selectedCategoryCount > 0,
                    CommandKind.Cancel       => _owner._collectionCancellation?.IsCancellationRequested == false,
                    _                        => false
                };
            }

            /// <inheritdoc/>
            public async void Execute(object parameter)
            {
                if (!CanExecute(parameter))
                {
                    return;
                }

                switch (_kind)
                {
                    case CommandKind.SelectAll:
                        _owner.SetAllCategories(true);
                        break;
                    case CommandKind.ClearAll:
                        _owner.SetAllCategories(false);
                        break;
                    case CommandKind.CreateReport:
                        await _owner.CreateReportAsync();
                        break;
                    case CommandKind.Cancel:
                        _owner.CancelCollection();
                        break;
                }
            }

            #endregion

            #region Events

            /// <inheritdoc/>
            public event EventHandler CanExecuteChanged
            {
                add { _owner.CommandsChanged += value; }
                remove { _owner.CommandsChanged -= value; }
            }

            #endregion
        }

        #endregion
    }
}
