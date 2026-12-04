// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.StorageSpaces;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Storage.Provider.StorageHardwareProvider>;

namespace BlackSharp.Hardware.Storage.Provider
{
    /// <summary>
    /// Provides storage hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class StorageHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareRediscoveryNotifier,
        IHardwareChangeNotifier<StorageHardware>,
        IHardwareBatchRefreshProvider,
        IStoragePoolSnapshotSource,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageHardwareProvider"/> class.
        /// </summary>
        public StorageHardwareProvider()
            : this(new StorageHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public StorageHardwareProvider(StorageHardwareProviderOptions options)
            : this(options?.DeviceAccess ?? Storage.DefaultRuntime, options)
        {
        }

        /// <summary>
        /// Initializes storage access with an optional driver for kernel SMART requests.
        /// </summary>
        /// <param name="driver">The optional driver for kernel SMART requests.</param>
        /// <param name="options">The storage provider options.</param>
        public StorageHardwareProvider(DriverDevice driver, StorageHardwareProviderOptions options)
            : this(options?.DeviceAccess ?? Storage.DefaultRuntime, options, driver)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageHardwareProvider"/> class.
        /// </summary>
        /// <param name="deviceAccess">The device access involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="deviceAccess"/> is <see langword="null"/>.
        /// </exception>
        internal StorageHardwareProvider(IStorageDeviceAccess deviceAccess, StorageHardwareProviderOptions options = null, DriverDevice driver = null)
        {
            if (deviceAccess == null)
            {
                throw new ArgumentNullException(nameof(deviceAccess));
            }

            var runtime = deviceAccess as StorageRuntime;

            _deviceAccess = runtime != null && driver != null
                ? new DriverStorageDeviceAccess(runtime, driver)
                : deviceAccess;

            _options = (options ?? new StorageHardwareProviderOptions()).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            _options.Validate();

            if (runtime != null)
            {
                // Subscribing to storage changes starts monitoring, so apply the filter before that subscription.
                runtime.ExcludeUsbDevices = _options.ExcludeUsbDevices;
            }

            if (_options.EnableHardwareChangeMonitoring)
            {
                _deviceAccess.DevicesChanged += OnDevicesChanged;
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device access state associated with this instance.
        /// </summary>
        private readonly IStorageDeviceAccess                   _deviceAccess;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<StorageHardware> _hardwareChangeTracker = new();

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly StorageHardwareProviderOptions         _options;

        /// <summary>
        /// Stable pool hardware nodes, independent of the physical disk tracker.
        /// </summary>
        private IReadOnlyList<StoragePoolHardware>              _poolHardware = Array.Empty<StoragePoolHardware>();

        /// <summary>
        /// The last disk list supplied by discovery, used only to resolve pool members.
        /// </summary>
        private IReadOnlyList<StorageDevice>                    _detectedDisks = Array.Empty<StorageDevice>();

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                                 _syncRoot              = new();

        /// <summary>
        /// Indicates whether disposal has started. Event publishers read this flag outside the state lock.
        /// </summary>
        private volatile bool _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<StorageHardware> Hardware =>
            _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            var disks = DiscoverStorageHardware();

            lock (_syncRoot)
            {
                return disks.Cast<IHardware>().Concat(_poolHardware).ToArray();
            }
        }

        /// <summary>
        /// Discovers storage hardware.
        /// </summary>
        /// <returns>The discover storage hardware entries.</returns>
        public IReadOnlyList<StorageHardware> DiscoverStorageHardware()
        {
            IReadOnlyList<StorageDevice> devices;

            lock (_syncRoot)
            {
                ThrowIfDisposed();

                try
                {
                    ClearPerformanceMeasurements();

                    devices = MeasurePerformance(nameof(_deviceAccess.GetDisks), _deviceAccess.GetDisks) ?? Array.Empty<StorageDevice>();

                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(StorageHardwareProvider),
                        $"Storage enumeration returned {devices.Count} device(s); Storage Spaces enabled={_options.EnableStorageSpacesHardware}.");
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Error, nameof(StorageHardwareProvider),
                        "Storage device enumeration failed; retaining previously discovered disks.", ex);

                    return _hardwareChangeTracker.Hardware;
                }
            }

            return ApplyDevices(devices);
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
            }

            // Unsubscribing can join the monitoring worker, which can still be entering the provider.
            if (_options.EnableHardwareChangeMonitoring)
            {
                _deviceAccess.DevicesChanged -= OnDevicesChanged;
            }
        }

        /// <inheritdoc/>
        public void RefreshHardware(IReadOnlyList<IHardware> hardware)
        {
            var storageHardware =
                (hardware ?? Array.Empty<IHardware>())
                    .OfType<StorageHardware>()
                    .ToArray();

            RefreshStorageHardware(storageHardware);

            // The batch path reads Spaceport once for all pools; it does not enumerate disks again.
            IReadOnlyList<StoragePoolHardware> poolHardware;
            IReadOnlyList<StorageDevice> detectedDisks;

            lock (_syncRoot)
            {
                poolHardware = _poolHardware;
                detectedDisks = _detectedDisks;
            }

            if (!_options.EnableStorageSpacesHardware || poolHardware.Count == 0)
            {
                return;
            }

            try
            {
                var snapshots = _deviceAccess.GetStoragePools(detectedDisks).ToDictionary(pool => pool.ID);

                // Reconcile each pool with the current snapshot or mark it unavailable if the pool is no longer present.
                foreach (var pool in poolHardware)
                {
                    if (snapshots.TryGetValue(pool.PoolID, out var snapshot))
                    {
                        pool.ApplySnapshot(snapshot);
                    }
                    else
                    {
                        pool.MarkUnavailable();

                        HardwareLog.Logger?.Log(LogLevel.Debug, nameof(StorageHardwareProvider),
                            $"Storage Spaces pool '{pool.PoolID}' was not present in the current snapshot.");
                    }
                }
            }
            catch (Exception ex)
            {
                HardwareLog.Logger?.Log(LogLevel.Warn, nameof(StorageHardwareProvider),
                    "Storage Spaces refresh failed; pool readings are marked unavailable.", ex);

                foreach (var pool in poolHardware)
                {
                    pool.MarkUnavailable();
                }
            }
        }

        /// <summary>
        /// Refreshes storage hardware.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        public void RefreshStorageHardware(IReadOnlyList<StorageHardware> hardware)
        {
            lock (_syncRoot)
            {
                ThrowIfDisposed();

                foreach (var item in hardware ?? Array.Empty<StorageHardware>())
                {
                    item?.Refresh();
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies devices.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <returns>The apply devices entries.</returns>
        private IReadOnlyList<StorageHardware> ApplyDevices(IReadOnlyList<StorageDevice> devices)
        {
            // Read pool metadata against precisely the disk objects returned by discovery.
            // Spaceport association never creates or probes another StorageDevice.
            IReadOnlyList<StoragePool> pools = Array.Empty<StoragePool>();

            if (_options.EnableStorageSpacesHardware)
            {
                try
                {
                    pools = _deviceAccess.GetStoragePools(devices) ?? Array.Empty<StoragePool>();
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(StorageHardwareProvider),
                        "Storage Spaces enumeration failed; physical disks remain available.", ex);

                    pools = Array.Empty<StoragePool>();
                }
            }

            IReadOnlyList<HardwareChangedEventArgs<StorageHardware>> changes;
            IReadOnlyList<StorageHardware>                           hardware;

            lock (_syncRoot)
            {
                ThrowIfDisposed();

                var existingByKey =
                    _hardwareChangeTracker.Hardware
                        .Where(item => !string.IsNullOrWhiteSpace(item?.StableKey))
                        .GroupBy(item => item.StableKey, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

                var uniqueKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var discovered = new List<StorageHardware>();

                // Reconcile each distinct detected disk with existing hardware in stable device order.
                foreach (var device in (devices ?? Array.Empty<StorageDevice>())
                    .Where(item => item != null)
                    .OrderBy(item => item.StorageDeviceNumber ?? uint.MaxValue)
                    .ThenBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase))
                {
                    var stableKey = StorageDeviceIdentityMatcher.GetStableKey(device);

                    if (string.IsNullOrWhiteSpace(stableKey)
                     || !uniqueKeys.Add(stableKey))
                    {
                        HardwareLog.Logger?.Log(LogLevel.Debug, nameof(StorageHardwareProvider),
                            "A storage device was skipped because its stable identity was missing or duplicated.");

                        continue;
                    }

                    try
                    {
                        if (existingByKey.TryGetValue(stableKey, out var existing)
                         && existing.LastRefreshSucceeded)
                        {
                            existing.ApplySnapshot(device);

                            discovered.Add(existing);
                        }
                        else
                        {
                            discovered.Add(new StorageHardware(device, _deviceAccess, _options));
                        }
                    }
                    catch (Exception ex)
                    {
                        // One malformed or disappearing device must not stop discovery.
                        HardwareLog.Logger?.Log(LogLevel.Warn, nameof(StorageHardwareProvider),
                            $"Storage hardware initialization failed for identity '{stableKey}'.", ex);
                    }
                }

                _detectedDisks = devices ?? Array.Empty<StorageDevice>();

                var existingPools = _poolHardware.ToDictionary(item => item.PoolID);
                var discoveredPools = new List<StoragePoolHardware>();

                // Reconcile each distinct detected pool with existing hardware in stable pool order.
                foreach (var pool in pools.Where(item => item != null && !item.IsPrimordial))
                {
                    if (existingPools.TryGetValue(pool.ID, out var poolHardware))
                    {
                        poolHardware.ApplySnapshot(pool);
                    }
                    else
                    {
                        poolHardware = new StoragePoolHardware(pool, this);
                    }

                    discoveredPools.Add(poolHardware);
                }

                _poolHardware = discoveredPools.AsReadOnly();

                changes  = _hardwareChangeTracker.Update(discovered);
                hardware = _hardwareChangeTracker.Hardware;
            }

            var handlers = HardwareChanged;

            // Publish the committed topology changes in order.
            foreach (var change in changes)
            {
                PublishWhileActive(handlers, handler => handler(this, change));
            }

            return hardware;
        }

        /// <summary>
        /// Reads the current pools against cached detected disk objects.
        /// </summary>
        IReadOnlyList<StoragePool> IStoragePoolSnapshotSource.ReadCurrentPools()
        {
            IReadOnlyList<StorageDevice> disks;

            lock (_syncRoot)
            {
                disks = _detectedDisks;
            }

            return _deviceAccess.GetStoragePools(disks);
        }

        /// <summary>
        /// Handles device-change notifications and requests hardware rediscovery.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The new detected disk list.</param>
        private void OnDevicesChanged(object sender, StorageDevicesChangedEventArgs e)
        {
            try
            {
                var devices = e?.Current;

                // A driver-bound provider probes the topology using its own SMART fallback.
                if (devices == null || _deviceAccess is DriverStorageDeviceAccess)
                {
                    DiscoverStorageHardware();
                }
                else
                {
                    ApplyDevices(devices);
                }

                PublishWhileActive(RediscoveryRequested, handler => handler(this, EventArgs.Empty));
            }
            catch (ObjectDisposedException)
            {
            }
            catch
            {
                // Asynchronous storage monitoring must remain resilient.
            }
        }

        /// <summary>
        /// Invokes subscribers until a disposal check observes that disposal has started.
        /// </summary>
        /// <typeparam name="THandler">The event delegate type.</typeparam>
        /// <param name="handlers">The subscriber list, or <see langword="null"/> if empty.</param>
        /// <param name="publish">The invocation for each subscriber.</param>
        private void PublishWhileActive<THandler>(THandler handlers, Action<THandler> publish)
            where THandler : Delegate
        {
            if (_disposed || handlers == null)
            {
                return;
            }

            // Check each subscriber separately because a previous handler can dispose the provider.
            foreach (THandler handler in handlers.GetInvocationList())
            {
                if (_disposed)
                {
                    return;
                }

                try
                {
                    publish(handler);
                }
                catch
                {
                    // A faulty subscriber must leave later subscribers eligible for notification.
                }
            }
        }

        /// <summary>
        /// Processes throw if disposed for the storage hardware component.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// Thrown when the operation is attempted after the object has been disposed.
        /// </exception>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(StorageHardwareProvider));
            }
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<StorageHardware>> HardwareChanged;

        /// <inheritdoc/>
        public event EventHandler RediscoveryRequested;

        #endregion
    }
}
