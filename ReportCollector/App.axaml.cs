// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using ReportCollector.Services;
using ReportCollector.ViewModels;
using ReportCollector.Views;

namespace ReportCollector
{
    /// <summary>
    /// Loads the application theme and constructs the report window.
    /// </summary>
    public sealed partial class App : Application
    {
        #region Public

        /// <inheritdoc/>
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);

            if (Design.IsDesignMode)
            {
                RequestedThemeVariant = ThemeVariant.Dark;
            }
        }

        /// <inheritdoc/>
        public override void OnFrameworkInitializationCompleted()
        {
            if (!Design.IsDesignMode && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                CreateDesktopWindow(desktop);
            }

            base.OnFrameworkInitializationCompleted();
        }

        #endregion

        #region Private

        /// <summary>
        /// Connects the main window to the collector and the desktop file picker.
        /// </summary>
        /// <param name="desktop">The running desktop application lifetime.</param>
        private static void CreateDesktopWindow(IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new ReportWindow();

            window.DataContext = new ReportWindowViewModel(
                new HardwareReportCollector(),
                new AvaloniaReportFilePicker(window.StorageProvider));

            desktop.MainWindow = window;
        }

        #endregion
    }
}
