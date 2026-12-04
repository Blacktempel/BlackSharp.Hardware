// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Network.Enumeration;
using BlackSharp.Hardware.Network.Models;
using BlackSharp.Hardware.Network.Monitoring;
using BlackSharp.Hardware.Network.Platform;
using System.Net.NetworkInformation;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Network.Provider.NetworkHardwareProvider>;

namespace BlackSharp.Hardware.Network.Provider
{
    /// <summary>
    /// Provides network hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class NetworkHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareRediscoveryNotifier,
        IHardwareChangeNotifier<NetworkHardware>,
        IHardwareBatchRefreshProvider,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkHardwareProvider"/> class.
        /// </summary>
        public NetworkHardwareProvider()
            : this(new NetworkHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public NetworkHardwareProvider(NetworkHardwareProviderOptions options)
            : this(new SystemNetworkInterfaceEnumerator(), null, options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkHardwareProvider"/> class.
        /// </summary>
        /// <param name="enumerator">The enumerator used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public NetworkHardwareProvider(
            INetworkInterfaceEnumerator enumerator,
            NetworkHardwareProviderOptions options = null)
            : this(enumerator, null, options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkHardwareProvider"/> class.
        /// </summary>
        /// <param name="enumerator">The enumerator used by the operation.</param>
        /// <param name="changeMonitor">The change monitor used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="enumerator"/> is <see langword="null"/>.
        /// </exception>
        public NetworkHardwareProvider(
            INetworkInterfaceEnumerator enumerator,
            INetworkChangeMonitor changeMonitor,
            NetworkHardwareProviderOptions options = null)
            : this(enumerator, changeMonitor, options, null)
        {
        }

        /// <summary>
        /// Initializes network discovery with the specified data source, change monitor and debounce timer.
        /// </summary>
        /// <param name="enumerator">Enumerates and reads network interfaces.</param>
        /// <param name="changeMonitor">Reports network changes, or <see langword="null"/> to use the system monitor.</param>
        /// <param name="options">The discovery options, or <see langword="null"/> to use the defaults.</param>
        /// <param name="debounceTimer">The timer owned by this provider, or <see langword="null"/> for a thread-pool timer.</param>
        /// <exception cref="ArgumentNullException"><paramref name="enumerator"/> is <see langword="null"/>.</exception>
        internal NetworkHardwareProvider(
            INetworkInterfaceEnumerator enumerator,
            INetworkChangeMonitor changeMonitor,
            NetworkHardwareProviderOptions options,
            INetworkChangeDebounceTimer debounceTimer)
        {
            _enumerator = enumerator ?? throw new ArgumentNullException(nameof(enumerator));
            _options    = (options ?? new NetworkHardwareProviderOptions()).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            if (_options.EnableHardwareChangeMonitoring)
            {
                if (debounceTimer != null)
                {
                    _changeDebounceTimer          = debounceTimer;
                    _changeDebounceTimer.Elapsed += OnChangeDebounceElapsed;
                }

                _changeMonitor                = changeMonitor ?? new SystemNetworkChangeMonitor();
                _changeMonitor.NetworkChanged += OnNetworkChanged;
            }
            else
            {
                changeMonitor?.Dispose();
                debounceTimer?.Dispose();
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the enumerator state associated with this instance.
        /// </summary>
        private readonly INetworkInterfaceEnumerator            _enumerator;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly NetworkHardwareProviderOptions         _options;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<NetworkHardware> _hardwareChangeTracker = new();

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                                 _syncRoot              = new();

        /// <summary>
        /// Stores the change monitor state associated with this instance.
        /// </summary>
        private readonly INetworkChangeMonitor                  _changeMonitor;

        /// <summary>
        /// Holds the timer armed by network change notifications.
        /// </summary>
        private INetworkChangeDebounceTimer _changeDebounceTimer;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool  _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<NetworkHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverNetworkHardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers network hardware.
        /// </summary>
        /// <returns>The discover network hardware entries.</returns>
        public IReadOnlyList<NetworkHardware> DiscoverNetworkHardware()
        {
            // Join platform interfaces with persisted hardware instances so rediscovery updates existing objects instead of duplicating adapters.
            IReadOnlyList<HardwareChangedEventArgs<NetworkHardware>> changes;
            IReadOnlyList<NetworkHardware>                           hardware;

            lock (_syncRoot)
            {
                ThrowIfDisposed();

                IReadOnlyList<NetworkInterfaceSnapshot> snapshots;

                try
                {
                    ClearPerformanceMeasurements();

                    snapshots = MeasurePerformance(
                        nameof(_enumerator.GetNetworkInterfaces),
                        () => _enumerator.GetNetworkInterfaces(
                            new NetworkInterfaceEnumerationOptions
                            {
                                IncludeInactiveInterfaces       = _options.IncludeInactiveInterfaces,
                                IncludeVirtualInterfaces        = _options.IncludeVirtualInterfaces,
                                IncludeLoopbackInterfaces       = _options.IncludeLoopbackInterfaces,
                                IncludeTunnelInterfaces         = _options.IncludeTunnelInterfaces,
                                IncludeHiddenOrFilterInterfaces = _options.IncludeHiddenOrFilterInterfaces,
                            }));
                }
                catch (Exception ex)
                {
                    HardwareLog.Log(LogLevel.Warn, "Network interface enumeration failed; previously discovered adapters are retained.", ex);
                    return _hardwareChangeTracker.Hardware;
                }

                if (snapshots == null)
                {
                    HardwareLog.Warn("Network interface enumeration returned no snapshot; previously discovered adapters are retained.");
                    return _hardwareChangeTracker.Hardware;
                }

                HardwareLog.Debug($"Network interface enumeration returned {snapshots.Count} candidate(s).");

                var discovered = CreateHardware(snapshots);

                changes  = _hardwareChangeTracker.Update(discovered);
                hardware = _hardwareChangeTracker.Hardware;
            }

            HardwareChangeTracker<NetworkHardware>.RaiseChanges(this, HardwareChanged, changes);

            return hardware;
        }

        /// <inheritdoc/>
        public void RefreshHardware(IReadOnlyList<IHardware> hardware)
        {
            var networkHardware =
                (hardware ?? Array.Empty<IHardware>())
                    .OfType<NetworkHardware>()
                    .ToArray();

            RefreshNetworkHardware(networkHardware);
        }

        /// <summary>
        /// Refreshes network hardware.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        public void RefreshNetworkHardware(IReadOnlyList<NetworkHardware> hardware)
        {
            hardware ??= Array.Empty<NetworkHardware>();

            lock (_syncRoot)
            {
                ThrowIfDisposed();

                // Enumerate a complete reading snapshot under the provider lock before reconciling persistent hardware objects.
                IReadOnlyList<NetworkInterfaceReading> readings;

                try
                {
                    var interfaceIDs = hardware
                        .Where(item => item != null)
                        .Select(item => item.InterfaceID)
                        .ToArray();

                    readings = _enumerator.GetNetworkInterfaceReadings(interfaceIDs) ?? Array.Empty<NetworkInterfaceReading>();
                }
                catch (Exception ex)
                {
                    MarkRefreshFailed(hardware);

                    HardwareLog.Log(LogLevel.Warn,
                        $"Network reading enumeration failed for {hardware.Count} adapter(s); previous readings are retained.", ex);

                    return;
                }

                var readingsByID = readings
                    .Where(reading => reading != null && !string.IsNullOrWhiteSpace(reading.ID))
                    .GroupBy(reading => reading.ID, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

                // Apply each grouped interface reading to its established hardware instance.
                foreach (var item in hardware)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    try
                    {
                        if (readingsByID.TryGetValue(item.InterfaceID, out var reading))
                        {
                            item.ApplyReading(reading);
                        }
                        else
                        {
                            item.MarkRefreshFailed();

                            HardwareLog.Debug($"No network reading was returned for interface ID '{item.InterfaceID}'.");
                        }
                    }
                    catch (Exception ex)
                    {
                        item.MarkRefreshFailed();

                        HardwareLog.Log(LogLevel.Warn,
                            $"Network reading for interface ID '{item.InterfaceID}' could not be applied.", ex);
                    }
                }
            }
        }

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

                if (_changeMonitor != null)
                {
                    _changeMonitor.NetworkChanged -= OnNetworkChanged;

                    _changeMonitor.Dispose();
                }

                if (_changeDebounceTimer != null)
                {
                    _changeDebounceTimer.Elapsed -= OnChangeDebounceElapsed;

                    _changeDebounceTimer.Dispose();
                    _changeDebounceTimer = null;
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates hardware.
        /// </summary>
        /// <param name="snapshots">The snapshots used by the operation.</param>
        /// <returns>The newly created hardware entries.</returns>
        private IReadOnlyList<NetworkHardware> CreateHardware(IReadOnlyList<NetworkInterfaceSnapshot> snapshots)
        {
            var existing = _hardwareChangeTracker.Hardware
                .Where(hardware => hardware?.Snapshot != null)
                .ToDictionary(hardware => hardware.Snapshot.ID, StringComparer.OrdinalIgnoreCase);

            var uniqueInterfaceIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int maximumInterfaces = _options.MaximumInterfaces <= 0
                ? int.MaxValue
                : _options.MaximumInterfaces;

            var result = new List<NetworkHardware>();

            // Deduplicate the current interface snapshots by stable ID while preferring richer candidates.
            foreach (var candidate in snapshots
                .Where(ShouldInclude)
                .OrderBy(snapshot => snapshot.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(snapshot => snapshot.ID, StringComparer.OrdinalIgnoreCase))
            {
                if (result.Count >= maximumInterfaces
                 || !uniqueInterfaceIDs.Add(candidate.ID))
                {
                    HardwareLog.Debug($"Network interface ID '{candidate.ID}' was skipped because the configured limit was reached or the ID is duplicated.");
                    continue;
                }

                try
                {
                    if (existing.TryGetValue(candidate.ID, out var hardware))
                    {
                        hardware.ApplySnapshot(candidate);

                        result.Add(hardware);
                    }
                    else
                    {
                        result.Add(new NetworkHardware(candidate, ReadReading, _options.SensorLifecycleOptions));
                    }
                }
                catch (Exception ex)
                {
                    // A malformed or disappearing interface must not stop discovery.
                    HardwareLog.Log(LogLevel.Warn,
                        $"Network interface ID '{candidate.ID}' could not be initialized.", ex);
                }
            }

            return result;
        }

        /// <summary>
        /// Processes should include for the network hardware component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ShouldInclude(NetworkInterfaceSnapshot snapshot)
        {
            // Apply explicit interface-kind exclusions before heuristic usefulness filtering so an
            // opt-in option always has predictable precedence.
            if (snapshot == null || string.IsNullOrWhiteSpace(snapshot.ID))
            {
                HardwareLog.Debug("A network interface without a stable ID was excluded.");
                return false;
            }

            if (!_options.IncludeLoopbackInterfaces
             && snapshot.InterfaceType == NetworkInterfaceType.Loopback)
            {
                HardwareLog.Debug($"Network interface ID '{snapshot.ID}' was excluded because loopback interfaces are disabled.");
                return false;
            }

            if (!_options.IncludeTunnelInterfaces
             && snapshot.InterfaceType == NetworkInterfaceType.Tunnel)
            {
                HardwareLog.Debug($"Network interface ID '{snapshot.ID}' was excluded because tunnel interfaces are disabled.");
                return false;
            }

            if (!_options.IncludeVirtualInterfaces && snapshot.IsVirtual)
            {
                HardwareLog.Debug($"Network interface ID '{snapshot.ID}' was excluded because virtual interfaces are disabled.");
                return false;
            }

            if (!_options.IncludeHiddenOrFilterInterfaces
             && (snapshot.IsHiddenOrFilterInterface
              || NetworkInterfaceClassifier.IsHiddenOrFilter(snapshot)))
            {
                HardwareLog.Debug($"Network interface ID '{snapshot.ID}' was excluded because hidden or filter interfaces are disabled.");
                return false;
            }

            if (!_options.IncludeInactiveInterfaces
             && snapshot.OperationalStatus != OperationalStatus.Up)
            {
                HardwareLog.Debug($"Network interface ID '{snapshot.ID}' was excluded because it is inactive.");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Reads reading from the underlying device or platform.
        /// </summary>
        /// <param name="interfaceID">The interface identifier.</param>
        /// <returns>The reading value read from the underlying device or platform.</returns>
        private NetworkInterfaceReading ReadReading(string interfaceID)
        {
            try
            {
                return _enumerator.TryGetNetworkInterfaceReading(interfaceID, out var reading)
                     ? reading
                     : null;
            }
            catch (Exception ex)
            {
                HardwareLog.Log(LogLevel.Debug, $"Network reading failed for interface ID '{interfaceID}'.", ex);
                return null;
            }
        }

        /// <summary>
        /// Processes mark refresh failed for the network hardware component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        private static void MarkRefreshFailed(IEnumerable<NetworkHardware> hardware)
        {
            foreach (var item in hardware)
            {
                item?.MarkRefreshFailed();
            }
        }

        /// <summary>
        /// Handles network changed notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        private void OnNetworkChanged(object sender, EventArgs e)
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                var delay = Math.Max(0, _options.HardwareChangeDebounceMilliseconds);

                if (_changeDebounceTimer == null)
                {
                    _changeDebounceTimer          = new NetworkChangeDebounceTimer();
                    _changeDebounceTimer.Elapsed += OnChangeDebounceElapsed;
                }

                _changeDebounceTimer.Restart(delay);
            }
        }

        /// <summary>
        /// Rediscovers adapters and publishes a rediscovery request when the delay elapses.
        /// </summary>
        /// <param name="sender">The timer whose debounce delay elapsed.</param>
        /// <param name="args">The timer event data.</param>
        private void OnChangeDebounceElapsed(object sender, EventArgs args)
        {
            try
            {
                DiscoverNetworkHardware();

                RediscoveryRequested.InvokeAllSafely(this, EventArgs.Empty);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Exception ex)
            {
                // Asynchronous change monitoring must remain resilient.
                HardwareLog.Log(LogLevel.Warn, "Network-change rediscovery failed.", ex);
            }
        }

        /// <summary>
        /// Processes throw if disposed for the network hardware component.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// Thrown when the operation is attempted after the object has been disposed.
        /// </exception>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(NetworkHardwareProvider));
            }
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<NetworkHardware>> HardwareChanged;

        /// <inheritdoc/>
        public event EventHandler RediscoveryRequested;

        #endregion
    }
}
