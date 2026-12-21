// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using BlackSharp.Hardware.Localization;
using BlackSharp.UI.Avalonia.Global;
using System.Globalization;

namespace ReportCollector
{
    /// <summary>
    /// Starts the desktop report collector.
    /// </summary>
    internal static class Program
    {
        #region Public

        /// <summary>
        /// Configures Avalonia for the current desktop platform.
        /// </summary>
        /// <returns>The desktop application builder.</returns>
        public static AppBuilder BuildAvaloniaApp()
        {
            return AvaloniaApplicationBuilder.Create<App>();
        }

        #endregion

        #region Private

        /// <summary>
        /// Selects English as the process culture and starts the desktop application.
        /// </summary>
        /// <param name="args">The arguments passed to the desktop lifetime.</param>
        /// <returns>The desktop lifetime exit code.</returns>
        [STAThread]
        private static int Main(string[] args)
        {
            var culture = CultureInfo.GetCultureInfo("en-US");

            CultureInfo.CurrentCulture                = culture;
            CultureInfo.CurrentUICulture              = culture;
            CultureInfo.DefaultThreadCurrentCulture   = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            HardwareLocalization.Culture             = culture;

            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        #endregion
    }
}
