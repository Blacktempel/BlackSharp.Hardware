// SPDX-License-Identifier: MPL-2.0

using ReportCollector.Models;
using ReportCollector.Services;
using ReportCollector.ViewModels;

namespace ReportCollector.Tests.ViewModels
{
    /// <summary>
    /// Verifies the report window's selection and save commands.
    /// </summary>
    [TestClass]
    public sealed class ReportWindowViewModelTests
    {
        #region Public

        /// <summary>
        /// Verifies that the designer shows the hardware selection with the collection command disabled.
        /// </summary>
        [TestMethod]
        public void PreviewShowsHardwareChoicesAndDisablesCollection()
        {
            // Arrange
            var preview = ReportWindowViewModel.CreateDesignPreview();

            // Act
            preview.CreateReportCommand.Execute(null);

            // Assert
            Assert.IsTrue(preview.Categories.All(category => category.IsSelected));
            Assert.IsFalse(preview.CreateReportCommand.CanExecute(null));
            Assert.IsFalse(preview.IsBusy);

            Assert.IsNull(preview.SavedReportPath);

            Assert.AreEqual("Cooler / AIO", preview.Categories.Single(category => category.Category == ReportHardwareCategories.Cooler   ).Name);
            Assert.AreEqual("Firmware"    , preview.Categories.Single(category => category.Category == ReportHardwareCategories.Firmware ).Name);
            Assert.AreEqual("Other"       , preview.Categories.Single(category => category.Category == ReportHardwareCategories.Mainboard).Name);
        }

        /// <summary>
        /// Verifies the default selection includes every hardware category.
        /// </summary>
        [TestMethod]
        public void DefaultSelectionIncludesAllHardwareAndOmitsNames()
        {
            // Arrange
            var collector = new RecordingCollector();

            // Act
            var viewModel = new ReportWindowViewModel(collector, new ReportFilePicker("Report.txt"));
            viewModel.CreateReportCommand.Execute(null);

            // Assert
            Assert.IsTrue(viewModel.Categories.All(category => category.IsSelected));
            Assert.AreEqual(ReportHardwareCategories.All, collector.Request.Categories);

            Assert.IsFalse(collector.Request.IncludeComputerName);
            Assert.IsFalse(collector.Request.IncludeUserName);

            Assert.AreEqual("Report.txt", viewModel.SavedReportPath);
        }

        /// <summary>
        /// Verifies that the selected hardware and identity choices reach the collector.
        /// </summary>
        /// <param name="includeComputerName">Whether to include the computer name.</param>
        /// <param name="includeUserName">Whether to include the user name.</param>
        [TestMethod]
        [DataRow(true, false)]
        [DataRow(false, true)]
        public void SelectedHardwareAndIdentityOptionsArePassedIndependently(bool includeComputerName, bool includeUserName)
        {
            // Arrange
            var collector = new RecordingCollector();

            var viewModel = new ReportWindowViewModel(collector, new ReportFilePicker("Report.txt"))
            {
                IncludeComputerName = includeComputerName,
                IncludeUserName     = includeUserName
            };

            // Act
            viewModel.ClearAllCommand.Execute(null);

            bool couldSaveWithNoCategories = viewModel.CreateReportCommand.CanExecute(null);

            viewModel.Categories.Single(category => category.Category == ReportHardwareCategories.Storage).IsSelected = true;
            viewModel.Categories.Single(category => category.Category == ReportHardwareCategories.Memory).IsSelected = true;
            viewModel.CreateReportCommand.Execute(null);

            // Assert
            Assert.IsFalse(couldSaveWithNoCategories);

            Assert.AreEqual(ReportHardwareCategories.Storage | ReportHardwareCategories.Memory, collector.Request.Categories);
            Assert.AreEqual(includeComputerName, collector.Request.IncludeComputerName);
            Assert.AreEqual(includeUserName    , collector.Request.IncludeUserName);
        }

        /// <summary>
        /// Verifies that dismissing the file dialog leaves the collector idle.
        /// </summary>
        [TestMethod]
        public void DismissingTheSaveDialogDoesNotCollectHardware()
        {
            // Arrange
            var collector = new RecordingCollector();
            var viewModel = new ReportWindowViewModel(collector, new ReportFilePicker(null));

            // Act
            viewModel.CreateReportCommand.Execute(null);

            // Assert
            Assert.IsNull(collector.Request);

            Assert.IsFalse(viewModel.IsBusy);
            Assert.IsFalse(viewModel.HasSavedReport);
        }

        /// <summary>
        /// Verifies that a saved failure report remains visible.
        /// </summary>
        [TestMethod]
        public void SavedFailureReportIsVisible()
        {
            // Arrange
            var collector = new RecordingCollector { Outcome = ReportCollectionOutcome.FailureReport };
            var viewModel = new ReportWindowViewModel(collector, new ReportFilePicker("Report.txt"));

            // Act
            viewModel.CreateReportCommand.Execute(null);

            // Assert
            Assert.AreEqual("Report.txt", viewModel.SavedReportPath);
            Assert.AreEqual("Hardware collection failed. A diagnostic report was saved.", viewModel.Status);

            Assert.IsFalse(viewModel.IsBusy);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Captures the request sent by a save command.
        /// </summary>
        private sealed class RecordingCollector : IHardwareReportCollector
        {
            #region Properties

            /// <summary>
            /// Gets the captured collection request.
            /// </summary>
            public ReportCollectionRequest Request { get; private set; }

            /// <summary>
            /// Gets or sets the kind of report the collector returns.
            /// </summary>
            public ReportCollectionOutcome Outcome { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public Task<ReportCollectionOutcome> CollectAsync(ReportCollectionRequest request, string reportPath,
                IProgress<string> progress, CancellationToken cancellationToken)
            {
                Request = request;

                return Task.FromResult(Outcome);
            }

            #endregion
        }

        /// <summary>
        /// Returns a fixed path for the save dialog.
        /// </summary>
        private sealed class ReportFilePicker : IReportFilePicker
        {
            #region Constructor

            /// <summary>
            /// Sets the result returned by the dialog.
            /// </summary>
            /// <param name="path">The chosen path, or <see langword="null"/> when dismissed.</param>
            public ReportFilePicker(string path)
            {
                _path = path;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the result of the dialog.
            /// </summary>
            private readonly string _path;

            #endregion

            #region Public

            /// <inheritdoc/>
            public Task<string> PickReportPathAsync()
            {
                return Task.FromResult(_path);
            }

            #endregion
        }

        #endregion
    }
}
