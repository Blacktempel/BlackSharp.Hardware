// SPDX-License-Identifier: MPL-2.0

using Avalonia.Platform.Storage;
using UiText = ReportCollector.Resources.ReportStrings;

namespace ReportCollector.Services
{
    /// <summary>
    /// Selects a local report file using Avalonia's save dialog.
    /// </summary>
    internal sealed class AvaloniaReportFilePicker : IReportFilePicker
    {
        #region Constructor

        /// <summary>
        /// Creates a report file picker for the report window.
        /// </summary>
        /// <param name="storageProvider">The window's platform storage provider.</param>
        internal AvaloniaReportFilePicker(IStorageProvider storageProvider)
        {
            _storageProvider = storageProvider;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Opens the desktop save dialog.
        /// </summary>
        private readonly IStorageProvider _storageProvider;

        #endregion

        #region Public

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">
        /// The desktop cannot open a save dialog or the selected file has no local path.
        /// </exception>
        public async Task<string> PickReportPathAsync()
        {
            if (!_storageProvider.CanSave)
            {
                throw new InvalidOperationException(UiText.SaveDialogUnavailable);
            }

            var textFile = new FilePickerFileType(UiText.SaveDialogTextFile)
            {
                Patterns = new[] { "*.txt" }
            };

            using var file = await _storageProvider.SaveFilePickerAsync(
                new FilePickerSaveOptions
                {
                    Title               = UiText.SaveDialogTitle,
                    SuggestedFileName   = $"HardwareReport-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
                    DefaultExtension    = "txt",
                    FileTypeChoices     = new[] { textFile },
                    ShowOverwritePrompt = true,
                });

            if (file == null)
            {
                return null;
            }

            return file.TryGetLocalPath() ?? throw new InvalidOperationException(UiText.SaveDialogLocalFileRequired);
        }

        #endregion
    }
}
