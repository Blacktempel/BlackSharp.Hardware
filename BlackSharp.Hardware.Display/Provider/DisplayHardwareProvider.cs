// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Display.Enumeration;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Monitoring;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Display.Provider.DisplayHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Display.Provider
{
    /// <summary>
    /// Provides display hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class DisplayHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareRediscoveryNotifier,
        IHardwareChangeNotifier<DisplayHardware>,
        IDisplayDeviceEnumerator,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayHardwareProvider"/> class.
        /// </summary>
        public DisplayHardwareProvider()
            : this(new DisplayHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public DisplayHardwareProvider(DisplayHardwareProviderOptions options)
            : this(CreatePlatformEnumerator(options), options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayHardwareProvider"/> class.
        /// </summary>
        /// <param name="enumerator">The enumerator used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="enumerator"/> is <see langword="null"/>.
        /// </exception>
        public DisplayHardwareProvider(IDisplayDeviceEnumerator enumerator, DisplayHardwareProviderOptions options = null)
        {
            _enumerator = enumerator ?? throw new ArgumentNullException(nameof(enumerator));

            _options = options?.Clone() ?? new DisplayHardwareProviderOptions();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            _changeTracker = new DisplayHardwareChangeTracker(this, _enumerator as IDisplayTopologyEnumerator, _options);
            _changeTracker.HardwareChanged += OnMonitoredHardwareChanged;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the enumerator state associated with this instance.
        /// </summary>
        private readonly IDisplayDeviceEnumerator       _enumerator;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly DisplayHardwareProviderOptions _options;

        /// <summary>
        /// Stores the change tracker state associated with this instance.
        /// </summary>
        private readonly DisplayHardwareChangeTracker   _changeTracker;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<DisplayHardware> Hardware => _changeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverDisplayHardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers display hardware.
        /// </summary>
        /// <returns>The discover display hardware entries.</returns>
        public IReadOnlyList<DisplayHardware> DiscoverDisplayHardware()
        {
            var update = _changeTracker.Refresh();

            RaiseHardwareChanged(update.Changes);

            return update.Hardware;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _changeTracker.HardwareChanged -= OnMonitoredHardwareChanged;

            _changeTracker.Dispose();
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        IReadOnlyList<DisplayDeviceInfo> IDisplayDeviceEnumerator.GetDisplays()
        {
            ClearPerformanceMeasurements();

            return MeasurePerformance(nameof(_enumerator.GetDisplays), _enumerator.GetDisplays);
        }

        /// <summary>
        /// Handles monitored hardware changed notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        private void OnMonitoredHardwareChanged(object sender, DisplayHardwareChangesDetectedEventArgs e)
        {
            RaiseHardwareChanged(e.Changes);

            RediscoveryRequested.InvokeAllSafely(this, EventArgs.Empty);
        }

        /// <summary>
        /// Processes raise hardware changed for the display hardware component.
        /// </summary>
        /// <param name="changes">The changes used by the operation.</param>
        private void RaiseHardwareChanged(IReadOnlyList<HardwareChangedEventArgs<DisplayHardware>> changes)
        {
            foreach (var change in changes)
            {
                HardwareChanged.InvokeAllSafely(this, change);
            }
        }

        /// <summary>
        /// Creates platform enumerator.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>A new platform enumerator instance.</returns>
        private static IDisplayDeviceEnumerator CreatePlatformEnumerator(DisplayHardwareProviderOptions options)
        {
            options = options?.Clone() ?? new DisplayHardwareProviderOptions();

            if (PlatformOperatingSystem.IsWindows())
            {
                return new WindowsDisplayDeviceEnumerator(options);
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return new LinuxDisplayDeviceEnumerator(options);
            }

            if (PlatformOperatingSystem.IsMacOS())
            {
                return new MacOSDisplayDeviceEnumerator(options);
            }

            return EmptyDisplayDeviceEnumerator.Instance;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<DisplayHardware>> HardwareChanged;

        /// <inheritdoc/>
        public event EventHandler RediscoveryRequested;

        #endregion

        #region Nested Types

        /// <summary>
        /// Discovers empty display device entries exposed by the system.
        /// </summary>
        sealed class EmptyDisplayDeviceEnumerator : IDisplayDeviceEnumerator
        {
            #region Fields

            /// <summary>
            /// Stores the shared instance state used across component instances.
            /// </summary>
            public static readonly EmptyDisplayDeviceEnumerator Instance = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
            {
                return Array.Empty<DisplayDeviceInfo>();
            }

            #endregion
        }

        #endregion
    }
}
