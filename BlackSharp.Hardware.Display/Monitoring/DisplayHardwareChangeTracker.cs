// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Display.Enumeration;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Provider;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Display.Provider.DisplayHardwareProvider>;

namespace BlackSharp.Hardware.Display.Monitoring
{
    /// <summary>
    /// Provides the display hardware change tracker implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class DisplayHardwareChangeTracker : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayHardwareChangeTracker"/> class.
        /// </summary>
        /// <param name="displayEnumerator">The source of detected display descriptors.</param>
        /// <param name="topologyEnumerator">The optional source of display topology keys.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the display source or options are <see langword="null"/>.
        /// </exception>
        public DisplayHardwareChangeTracker(
            IDisplayDeviceEnumerator displayEnumerator,
            IDisplayTopologyEnumerator topologyEnumerator,
            DisplayHardwareProviderOptions options)
        {
            _displayEnumerator  = displayEnumerator ?? throw new ArgumentNullException(nameof(displayEnumerator));
            _topologyEnumerator = topologyEnumerator;
            _options            = options?.Clone() ?? throw new ArgumentNullException(nameof(options));

            if (_options.EnableHardwareChangeMonitoring)
            {
                var interval = Math.Max(MinimumPollingIntervalMilliseconds, _options.HardwareChangePollingIntervalMilliseconds);

                _timer = new Timer(OnTimerElapsed, null, interval, interval);
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed minimum polling interval milliseconds value used by this component.
        /// </summary>
        private const int MinimumPollingIntervalMilliseconds = 100;

        /// <summary>
        /// Supplies the current display descriptors.
        /// </summary>
        private readonly IDisplayDeviceEnumerator               _displayEnumerator;

        /// <summary>
        /// Supplies display topology keys, when supported.
        /// </summary>
        private readonly IDisplayTopologyEnumerator             _topologyEnumerator;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly DisplayHardwareProviderOptions         _options;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                                 _syncRoot = new();

        /// <summary>
        /// Stores the timer state associated with this instance.
        /// </summary>
        private readonly Timer                                  _timer;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool                                            _disposed;

        /// <summary>
        /// Stores the has snapshot state associated with this instance.
        /// </summary>
        private bool                                            _hasSnapshot;

        /// <summary>
        /// Stores the known hardware entries used by this component.
        /// </summary>
        private IReadOnlyList<DisplayHardware>                  _hardware     = Array.Empty<DisplayHardware>();

        /// <summary>
        /// Stores the known hardware by ID entries used by this component.
        /// </summary>
        private Dictionary<string, DisplayHardware>             _hardwareByID = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores the known topology keys entries used by this component.
        /// </summary>
        private IReadOnlyList<string>                           _topologyKeys;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the hardware associated with this instance.
        /// </summary>
        public IReadOnlyList<DisplayHardware> Hardware
        {
            get
            {
                lock (_syncRoot)
                {
                    return _hardware.ToArray();
                }
            }
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
            }

            _timer?.Dispose();
        }

        /// <summary>
        /// Processes refresh for the display hardware change tracker component.
        /// </summary>
        /// <returns>The value produced by refresh.</returns>
        public DisplayHardwareSnapshotUpdate Refresh()
        {
            lock (_syncRoot)
            {
                ThrowIfDisposed();

                IReadOnlyList<DisplayDeviceInfo> displays;

                try
                {
                    displays = _displayEnumerator.GetDisplays() ?? Array.Empty<DisplayDeviceInfo>();
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(DisplayHardwareChangeTracker),
                        "Display enumeration failed; previously discovered displays are retained.", ex);

                    return new DisplayHardwareSnapshotUpdate(
                        _hardware.ToArray(),
                        Array.Empty<HardwareChangedEventArgs<DisplayHardware>>());
                }

                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(DisplayHardwareChangeTracker),
                    $"Display enumeration returned {displays.Count} candidate(s).");

                return ApplySnapshot(displays);
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes a topology check immediately.
        /// </summary>
        internal void ProcessTopologyCheck()
        {
            OnTimerElapsed(null);
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies snapshot.
        /// </summary>
        /// <param name="displays">The displays used by the operation.</param>
        /// <returns>The value produced by apply snapshot.</returns>
        private DisplayHardwareSnapshotUpdate ApplySnapshot(IReadOnlyList<DisplayDeviceInfo> displays)
        {
            // Diff snapshots by stable display identity so reconnects update instances while genuine removals are reported once.
            var maximumDisplays     = Math.Max(0, _options.MaximumDisplays);
            var currentHardware     = new List<DisplayHardware>();
            var currentHardwareByID = new Dictionary<string, DisplayHardware>(StringComparer.OrdinalIgnoreCase);

            // Build a deduplicated hardware snapshot from the displays admitted by the configured limit.
            foreach (var display in displays)
            {
                if (display == null || currentHardware.Count >= maximumDisplays)
                {
                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(DisplayHardwareChangeTracker),
                        display == null
                            ? "A null display candidate was skipped."
                            : $"A display candidate was skipped because the configured maximum of {maximumDisplays} was reached.");

                    continue;
                }

                var hardware = new DisplayHardware(display, _options.IncludeRawEDIDInformation);

                if (currentHardwareByID.ContainsKey(hardware.ID))
                {
                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(DisplayHardwareChangeTracker),
                        $"Duplicate display ID '{hardware.ID}' was skipped.");

                    continue;
                }

                currentHardware.Add(hardware);
                currentHardwareByID.Add(hardware.ID, hardware);
            }

            var changes =
                _hasSnapshot
                    ? CreateChanges(currentHardware, currentHardwareByID)
                    : Array.Empty<HardwareChangedEventArgs<DisplayHardware>>();

            _hardware     = currentHardware.ToArray();
            _hardwareByID = currentHardwareByID;
            _hasSnapshot  = true;
            _topologyKeys = _topologyEnumerator == null
                ? null
                : NormalizeTopologyKeys(currentHardware.Select(hardware => hardware.Display.ID));

            HardwareLog.Logger?.Log(LogLevel.Debug, nameof(DisplayHardwareChangeTracker),
                $"Display snapshot applied: hardware={_hardware.Count}, changes={changes.Count}.");

            return new DisplayHardwareSnapshotUpdate(_hardware.ToArray(), changes);
        }

        /// <summary>
        /// Creates changes.
        /// </summary>
        /// <param name="currentHardware">The current hardware used by the operation.</param>
        /// <param name="currentHardwareByID">The current hardware by identifier.</param>
        /// <returns>The newly created changes entries.</returns>
        private IReadOnlyList<HardwareChangedEventArgs<DisplayHardware>> CreateChanges(
            IReadOnlyList<DisplayHardware> currentHardware,
            IReadOnlyDictionary<string, DisplayHardware> currentHardwareByID)
        {
            var changes = new List<HardwareChangedEventArgs<DisplayHardware>>();

            foreach (var previousHardware in _hardware)
            {
                if (!currentHardwareByID.ContainsKey(previousHardware.ID))
                {
                    changes.Add(
                        new HardwareChangedEventArgs<DisplayHardware>(previousHardware, HardwareChangeType.Removed));
                }
            }

            foreach (var current in currentHardware)
            {
                if (!_hardwareByID.ContainsKey(current.ID))
                {
                    changes.Add(new HardwareChangedEventArgs<DisplayHardware>(current, HardwareChangeType.Added));
                }
            }

            return changes;
        }

        /// <summary>
        /// Handles timer elapsed notifications and updates the associated state.
        /// </summary>
        /// <param name="state">The state used by the operation.</param>
        private void OnTimerElapsed(object state)
        {
            DisplayHardwareSnapshotUpdate update;
            try
            {
                if (!HasTopologyChanged())
                {
                    return;
                }

                update = Refresh();
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            if (update.Changes.Count == 0)
            {
                return;
            }

            var eventArgs = new DisplayHardwareChangesDetectedEventArgs(update.Changes);

            HardwareChanged.InvokeAllSafely(this, eventArgs);
        }

        /// <summary>
        /// Determines whether topology changed.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool HasTopologyChanged()
        {
            lock (_syncRoot)
            {
                ThrowIfDisposed();

                if (_topologyEnumerator == null || _topologyKeys == null)
                {
                    return true;
                }

                return !TryEnumerateTopologyKeys(out var currentKeys)
                    || !_topologyKeys.SequenceEqual(currentKeys, StringComparer.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// Attempts to enumerate topology keys.
        /// </summary>
        /// <param name="topologyKeys">When this method returns, contains the topology keys result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryEnumerateTopologyKeys(out IReadOnlyList<string> topologyKeys)
        {
            topologyKeys = null;

            if (_topologyEnumerator == null)
            {
                return false;
            }

            try
            {
                topologyKeys = NormalizeTopologyKeys(_topologyEnumerator.GetDisplayTopologyKeys() ?? Array.Empty<string>());

                return true;
            }
            catch (Exception ex)
            {
                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(DisplayHardwareChangeTracker),
                    "Display topology keys could not be enumerated; a full display refresh will be attempted.", ex);

                return false;
            }
        }

        /// <summary>
        /// Normalizes topology keys.
        /// </summary>
        /// <param name="keys">The keys used by the operation.</param>
        /// <returns>The normalized topology keys entries.</returns>
        private static IReadOnlyList<string> NormalizeTopologyKeys(IEnumerable<string> keys)
        {
            return keys
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        /// <summary>
        /// Processes throw if disposed for the display hardware change tracker component.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// Thrown when the operation is attempted after the object has been disposed.
        /// </exception>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(DisplayHardwareChangeTracker));
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when hardware changed.
        /// </summary>
        public event EventHandler<DisplayHardwareChangesDetectedEventArgs> HardwareChanged;

        #endregion
    }

}
