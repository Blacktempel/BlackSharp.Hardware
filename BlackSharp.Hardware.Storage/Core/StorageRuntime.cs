// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Hardware;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Smart;
using BlackSharp.Hardware.Storage.StorageSpaces;
using BlackSharp.Hardware.Storage.Utilities;
using System.Diagnostics.CodeAnalysis;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Owns storage enumeration settings, topology snapshots and monitoring workers.
    /// </summary>
    internal sealed class StorageRuntime : IStorageDeviceAccess, IDisposable
    {
        #region Constructor

        /// <summary>
        /// Creates a runtime with its own topology state plus monitoring workers.
        /// </summary>
        /// <param name="platform">The source of disk I/O plus device notifications.</param>
        /// <exception cref="ArgumentNullException">The platform is null.</exception>
        internal StorageRuntime(IStoragePlatform platform)
        {
            _platform = platform ?? throw new ArgumentNullException(nameof(platform));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Supplies the disk access plus notification operations for this runtime.
        /// </summary>
        private readonly IStoragePlatform _platform;

        /// <summary>
        /// Indicates whether the runtime's monitoring resources have been disposed.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Limits each monitoring worker join to five seconds.
        /// </summary>
        private const int MonitoringThreadStopTimeoutMilliseconds = 5000;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Serializes topology, partition and removable-media scans.
        /// </summary>
        private readonly object _scanRoot = new();

        /// <summary>
        /// Wakes the rescan thread when storage topology may have changed.
        /// </summary>
        private readonly AutoResetEvent _rescanSignal = new(false);

        /// <summary>
        /// Wakes the rescan thread when the partition refresh interval changes.
        /// </summary>
        private readonly AutoResetEvent _partitionRefreshScheduleSignal = new(false);

        /// <summary>
        /// Signals all monitoring workers to stop.
        /// </summary>
        private readonly ManualResetEvent _monitoringStopSignal = new(false);

        /// <summary>
        /// References the worker listening for platform device notifications.
        /// </summary>
        private Thread _messageLoopThread;

        /// <summary>
        /// References the worker handling topology changes and scheduled partition scans.
        /// </summary>
        private Thread _rescanThread;

        /// <summary>
        /// References the worker polling removable-media state.
        /// </summary>
        private Thread _mediaWatchThread;

        /// <summary>
        /// Indicates whether the monitoring workers have been started.
        /// </summary>
        private bool _monitoringStarted;

        /// <summary>
        /// Indicates whether a stop request is being joined.
        /// </summary>
        private bool _monitoringStopping;

        /// <summary>
        /// Tracks whether a caller requested monitoring.
        /// </summary>
        private bool _explicitMonitoringStarted;

        /// <summary>
        /// Stores whether subsequent scans and individual refreshes must omit USB-backed disks.
        /// </summary>
        private bool _excludeUsbDevices = false;

        /// <summary>
        /// Defines the delay between removable-media presence checks.
        /// </summary>
        private TimeSpan _mediaWatchLoopDelay = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Stores the interval between independent partition checks.
        /// </summary>
        private TimeSpan _partitionRefreshInterval = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Stores the latest visible disk snapshot.
        /// </summary>
        private List<StorageDevice> _currentDisks = new();

        /// <summary>
        /// Stores the devices tracked by the removable-media worker.
        /// </summary>
        private List<StorageDevice> _mediaWatchDevices = new();

        /// <summary>
        /// Stores the most recent media state by device identity.
        /// </summary>
        private Dictionary<string, bool?> _removableMediaStates = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores the subscribers to this runtime's topology changes.
        /// </summary>
        private EventHandler<StorageDevicesChangedEventArgs> _devicesChanged;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets whether USB storage devices are excluded from discovery, refreshes, wake-up and monitoring.
        /// </summary>
        /// <remarks>
        /// An active scan uses its captured setting. Changing the value requests a new monitoring scan.
        /// </remarks>
        internal bool ExcludeUsbDevices
        {
            get
            {
                lock (_syncRoot)
                {
                    return _excludeUsbDevices;
                }
            }
            set
            {
                lock (_syncRoot)
                {
                    if (_excludeUsbDevices == value)
                    {
                        return;
                    }

                    _excludeUsbDevices = value;

                    if (_monitoringStarted && !_monitoringStopping)
                    {
                        _rescanSignal.Set();
                    }
                }
            }
        }

        /// <summary>
        /// Gets or sets the delay between removable-media polling cycles.<br/>
        /// Default is 1 second.
        /// </summary>
        /// <remarks>Setting a very low value may increase CPU usage, while setting a
        /// very high value may cause slower reaction to media changes.</remarks>
        internal TimeSpan MediaWatchLoopDelay
        {
            get
            {
                lock (_syncRoot)
                {
                    return _mediaWatchLoopDelay;
                }
            }
            set
            {
                if (value <= TimeSpan.Zero)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                lock (_syncRoot)
                {
                    _mediaWatchLoopDelay = value;
                }
            }
        }

        /// <summary>
        /// Gets or sets how often monitored disks have their partitions checked.
        /// Zero disables periodic checks; device notifications and explicit refreshes remain available.
        /// </summary>
        /// <remarks>The default interval is five minutes.</remarks>
        internal TimeSpan PartitionRefreshInterval
        {
            get
            {
                lock (_syncRoot)
                {
                    return _partitionRefreshInterval;
                }
            }
            set
            {
                if (value < TimeSpan.Zero
                 || (value > TimeSpan.Zero && value < TimeSpan.FromMilliseconds(1))
                 || value.TotalMilliseconds > int.MaxValue)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                lock (_syncRoot)
                {
                    _partitionRefreshInterval = value;
                }

                _partitionRefreshScheduleSignal.Set();
            }
        }

        /// <summary>
        /// Gets a snapshot of the currently cached storage devices.
        /// </summary>
        internal List<StorageDevice> CurrentDisks
        {
            get
            {
                lock (_syncRoot)
                {
                    return StorageDeviceCloneHelper.CloneList(_currentDisks);
                }
            }
        }

        #endregion

        #region Public

        /// <summary>
        /// Stops the runtime's monitoring workers and releases its signals.
        /// </summary>
        public void Dispose()
        {
            Thread messageLoopThread;
            Thread rescanThread;
            Thread mediaWatchThread;

            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed                   = true;
                _explicitMonitoringStarted = false;
                _devicesChanged             = null;

                RequestMonitoringStopLocked(out messageLoopThread, out rescanThread, out mediaWatchThread);
            }

            WaitForMonitoringThreads(messageLoopThread, rescanThread, mediaWatchThread);

            lock (_syncRoot)
            {
                CompleteMonitoringStopLocked();

                // A worker may still own these signals if it did not stop before the join timeout.
                if (messageLoopThread?.IsAlive != true && rescanThread?.IsAlive != true && mediaWatchThread?.IsAlive != true)
                {
                    _monitoringStopSignal.Dispose();
                    _rescanSignal.Dispose();
                    _partitionRefreshScheduleSignal.Dispose();
                }
            }
        }

        /// <summary>
        /// Refreshes the current state of the specified storage device.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <param name="refreshProbeData">Whether to refresh the probe data.</param>
        /// <param name="refreshPartitions">Whether to refresh the partitions.</param>
        /// <param name="refreshSmartData">Whether to refresh SMART data as part of the probe data refresh.
        /// When disabled, previously collected SMART data is retained.</param>
        /// <returns>Whether the device state was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path
        /// and refresh only volatile disk data.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        public bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions, bool refreshSmartData)
        {
            return Refresh(device, refreshProbeData, refreshPartitions, refreshSmartData, null);
        }

        /// <inheritdoc/>
        public IStorageTransferCounterReader CreateTransferCounterReader()
        {
            return _platform.CreateTransferCounterReader();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Gets the list of currently visible storage devices.
        /// </summary>
        /// <returns>A list of <see cref="StorageDevice"/> objects representing the currently visible storage devices.</returns>
        internal List<StorageDevice> GetDisks()
        {
            return GetDisks(null);
        }

        /// <summary>
        /// Gets the currently visible disks using the supplied Windows kernel SMART fallback.
        /// </summary>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>The currently visible disks.</returns>
        internal List<StorageDevice> GetDisks(DriverDevice driver)
        {
            EnumerateStorageState(ExcludeUsbDevices, out var visibleDisks, out _, out _, driver);

            return visibleDisks;
        }

        /// <summary>
        /// Reads concrete Microsoft Storage Spaces pools, their spaces and member references.
        /// Mounted-volume usage is read from the spaces' virtual disk interfaces.
        /// </summary>
        /// <param name="disks">Already detected disk objects used to resolve member references.</param>
        /// <returns>The non-primordial pools reported by Spaceport, or an empty list on other platforms.</returns>
        /// <remarks>USB member references and mounted-volume usage are omitted while <see cref="ExcludeUsbDevices"/> is enabled.</remarks>
        internal List<StoragePool> GetStoragePools(IReadOnlyList<StorageDevice> disks)
        {
            if (disks == null)
            {
                throw new ArgumentNullException(nameof(disks));
            }

            var excludeUsbDevices = ExcludeUsbDevices;

            IReadOnlyList<StorageDevice> visibleDisks = excludeUsbDevices
                ? disks.Where(disk => !UsbStorageDeviceIdentifier.IsUsbDevice(disk)).ToList()
                : disks;

            var ioControl = OS.IsWindows() ? _platform.CreateIoControl() : null;
            var pools = WindowsStorageSpacesPoolReader.Enumerate(visibleDisks, ioControl);

            if (ioControl != null && !excludeUsbDevices)
            {
                // Resolve current virtual disk numbers and volume GUID paths independently of
                // the caller's disk snapshot, which may be empty or out of date.
                WindowsStorageSpaceVolumeReader.Populate(pools, ioControl);
            }

            return pools;
        }

        /// <summary>
        /// Reads a space's complete allocation extent table on demand and returns references
        /// to already detected pool members.
        /// </summary>
        /// <param name="pool">Pool containing the space.</param>
        /// <param name="space">Space whose extents are requested.</param>
        /// <param name="extentInfo">Validated extent snapshot on success.</param>
        /// <param name="maximumResponseBytes">Maximum Spaceport response allocation in bytes.</param>
        /// <returns>Whether a complete extent response was read and validated.</returns>
        internal bool TryGetStorageSpaceExtentDisks(StoragePool pool, StorageSpace space,
            out StorageSpaceExtentInfo extentInfo, int maximumResponseBytes = 128 * 1000 * 1000)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }

            if (space == null)
            {
                throw new ArgumentNullException(nameof(space));
            }

            if (space.PoolID != pool.ID)
            {
                throw new ArgumentException("The storage space does not belong to this pool.", nameof(space));
            }

            if (maximumResponseBytes < 0xBD8)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumResponseBytes));
            }

            return WindowsStorageSpacesPoolReader.TryReadSpaceExtents(pool, space,
                OS.IsWindows() ? _platform.CreateIoControl() : null, maximumResponseBytes, out extentInfo);
        }

        /// <summary>
        /// Refreshes the current state of the specified storage device, including partitions when their configured interval has elapsed.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <returns>Whether the device state was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path and refresh only volatile disk data where possible.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        internal bool Refresh(StorageDevice device)
        {
            return Refresh(device, true, IsPartitionRefreshDue(device), true);
        }

        /// <summary>
        /// Refreshes the current state of the specified storage device, including partitions when their configured interval has elapsed.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <param name="refreshSmartData">Whether to refresh SMART data. When disabled, previously collected SMART data is retained.</param>
        /// <returns>Whether the device state was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path and refresh only volatile disk data where possible.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        internal bool Refresh(StorageDevice device, bool refreshSmartData)
        {
            return Refresh(device, refreshSmartData, null);
        }

        /// <summary>
        /// Refreshes probe data and any due partitions using the supplied Windows kernel SMART fallback.
        /// </summary>
        /// <param name="device">The disk to refresh.</param>
        /// <param name="refreshSmartData">Whether to update the SMART attributes.</param>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>Whether the refresh changed the device snapshot.</returns>
        internal bool Refresh(StorageDevice device, bool refreshSmartData, DriverDevice driver)
        {
            return Refresh(device, true, IsPartitionRefreshDue(device), refreshSmartData, driver);
        }

        /// <summary>
        /// Refreshes volatile device telemetry for the specified storage device.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <returns>Whether the volatile data was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path and refresh only volatile disk data where possible.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        internal bool RefreshVolatileData(StorageDevice device)
        {
            return Refresh(device, true, false, true);
        }

        /// <summary>
        /// Refreshes the partitions of the specified storage device.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <returns>Whether the partitions were successfully refreshed or device had no changes.</returns>
        internal bool RefreshPartitions(StorageDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            var excludeUsbDevices = ExcludeUsbDevices;

            if (StorageDeviceFilter.IsExcluded(device) || (excludeUsbDevices && UsbStorageDeviceIdentifier.IsUsbDevice(device)))
            {
                return false;
            }

            var changed = StoragePartitionReader.PopulatePartitions(device, _platform.CreateIoControl(), null, !excludeUsbDevices);

            device.LastUpdatedUtc = DateTime.UtcNow;

            return changed;
        }

        /// <summary>
        /// Refreshes the current state of the specified storage device.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <param name="refreshProbeData">Whether to refresh the probe data.</param>
        /// <param name="refreshPartitions">Whether to refresh the partitions.</param>
        /// <returns>Whether the device state was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path and refresh only volatile disk data where possible.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        internal bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions)
        {
            return Refresh(device, refreshProbeData, refreshPartitions, true);
        }

        /// <summary>
        /// Refreshes the requested parts of a device snapshot.
        /// </summary>
        /// <param name="device">The disk to refresh.</param>
        /// <param name="refreshProbeData">Whether to refresh the probe data.</param>
        /// <param name="refreshPartitions">Whether to refresh the partitions.</param>
        /// <param name="refreshSmartData">Whether to update SMART attributes when refreshing probe data.</param>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>Whether the refresh changed the device snapshot.</returns>
        /// <exception cref="ArgumentNullException">The device is null.</exception>
        internal bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions, bool refreshSmartData, DriverDevice driver)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            var excludeUsbDevices = ExcludeUsbDevices;

            if (StorageDeviceFilter.IsExcluded(device) || (excludeUsbDevices && UsbStorageDeviceIdentifier.IsUsbDevice(device)))
            {
                return false;
            }

            if (!refreshProbeData && !refreshPartitions)
            {
                if (!device.LastProbeInterrupted)
                {
                    device.LastUpdatedUtc = DateTime.UtcNow;
                }

                return false;
            }

            var ioControl = driver != null && _platform is SystemStoragePlatform
                ? StorageIoControlFactory.Create(driver)
                : _platform.CreateIoControl();

            var refreshed = StorageDeviceCloneHelper.Clone(device);

            if (refreshProbeData)
            {
                using var ioScope = StorageProbeIoScope.Begin(refreshed, ioControl);

                RefreshSingleDeviceProbeData(refreshed, ioControl, refreshSmartData);

                if (StorageProbeIoScope.ShouldStop(ioControl))
                {
                    // Keep the last complete readings.
                    device.ProbePlan            = refreshed.ProbePlan;
                    device.ProbeTrace           = refreshed.ProbeTrace;
                    device.LastProbeInterrupted = true;

                    return false;
                }

                refreshed.LastProbeInterrupted = false;
            }

            if (refreshPartitions)
            {
                StoragePartitionReader.PopulatePartitions(refreshed, ioControl, null, !excludeUsbDevices);
            }

            refreshed.LastUpdatedUtc = refreshed.LastProbeInterrupted ? device.LastUpdatedUtc : DateTime.UtcNow;

            return StorageDeviceCloneHelper.CopyInto(refreshed, device);
        }

        /// <summary>
        /// Starts monitoring storage devices for changes.
        /// </summary>
        internal void StartMonitoring()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(StorageRuntime));
                }

                _explicitMonitoringStarted = true;
            }

            EnsureMonitoringStarted();
        }

        /// <summary>
        /// Stops explicit storage device monitoring when no event subscribers are registered.
        /// </summary>
        internal void StopMonitoring()
        {
            lock (_syncRoot)
            {
                _explicitMonitoringStarted = false;
            }

            StopMonitoringIfUnused();
        }

        /// <summary>
        /// Refreshes the cached disks.
        /// </summary>
        internal void RefreshCachedDisks()
        {
            EnsureMonitoringStarted();

            HandleStorageTopologyChanged();
        }

        /// <summary>
        /// Attempts to wake up the specified device if it is currently powered off.
        /// </summary>
        /// <param name="device">The storage device to wake up. Must not be null.</param>
        [ExcludeFromCodeCoverage]
        internal void TryWakeUp(StorageDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            if (!StorageDeviceFilter.IsExcluded(device) && (!ExcludeUsbDevices || !UsbStorageDeviceIdentifier.IsUsbDevice(device)))
            {
                _platform.WakeUp(device);
            }
        }

        /// <summary>
        /// Reads the visible disk topology plus the media state of removable devices.
        /// </summary>
        /// <param name="excludeUsbDevices">The USB-exclusion value captured for this scan.</param>
        /// <param name="visibleDisks">Receives the disks with absent media removed.</param>
        /// <param name="mediaWatchDevices">Receives the disks that require media polling.</param>
        /// <param name="mediaStates">Receives the media states keyed by disk identity.</param>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        internal void EnumerateStorageState(bool excludeUsbDevices, out List<StorageDevice> visibleDisks,
            out List<StorageDevice> mediaWatchDevices, out Dictionary<string, bool?> mediaStates, DriverDevice driver = null)
        {
            var rawDisks = EnumerateRawDisks(excludeUsbDevices, driver);

            // Record media-watch devices even when absent media excludes them from the visible topology.
            mediaWatchDevices = StorageMediaPresenceMonitor.ExtractMediaWatchDevices(rawDisks, _platform);
            mediaStates       = StorageMediaPresenceMonitor.BuildStateSnapshot(mediaWatchDevices, _platform);
            visibleDisks      = StorageDeviceCloneHelper.CloneList(rawDisks);

            StorageMediaPresenceMonitor.FilterNoMediaDevices(visibleDisks, mediaStates, _platform);
        }

        /// <summary>
        /// Gets detected disks subject to the USB filter.
        /// </summary>
        /// <param name="excludeUsbDevices">The USB-exclusion value captured for this scan.</param>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>The permitted disks, or an empty list if the platform supplies none.</returns>
        internal List<StorageDevice> EnumerateRawDisks(bool excludeUsbDevices, DriverDevice driver = null)
        {
            var disks = (driver != null && _platform is SystemStoragePlatform system
                ? system.EnumerateRawDisks(excludeUsbDevices, driver)
                : _platform.EnumerateRawDisks(excludeUsbDevices)) ?? new List<StorageDevice>();

            return disks.Where(disk => !StorageDeviceFilter.IsExcluded(disk)
                                    && (!excludeUsbDevices || !UsbStorageDeviceIdentifier.IsUsbDevice(disk))).ToList();
        }

        /// <summary>
        /// Determines whether the configured partition refresh interval has elapsed for a disk.
        /// </summary>
        /// <param name="device">The disk being refreshed.</param>
        /// <returns>Whether another partition read is due.</returns>
        internal bool IsPartitionRefreshDue(StorageDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            TimeSpan interval = PartitionRefreshInterval;

            return OS.IsWindows() && interval > TimeSpan.Zero
                && (!device.PartitionsLastCheckedUtc.HasValue
                    || DateTime.UtcNow - device.PartitionsLastCheckedUtc.Value >= interval);
        }

        /// <summary>
        /// Reuses a compatible probe plan or redetects the probe strategy for this disk.
        /// </summary>
        /// <param name="device">The disk to refresh.</param>
        /// <param name="ioControl">The I/O access used for the probe.</param>
        /// <param name="refreshSmartData">Whether to replace the cached SMART data.</param>
        internal static void RefreshSingleDeviceProbeData(StorageDevice device, IStorageIoControl ioControl, bool refreshSmartData)
        {
            if (device == null || ioControl == null)
            {
                return;
            }

            var canUseCachedProbePlan = CanUseCachedProbePlanForRefresh(device);

            device.ProbeTrace = new List<string>();

            if (!canUseCachedProbePlan)
            {
                if (refreshSmartData)
                {
                    ResetVolatileProbeData(device);
                }

                // Refresh the IOCTL-backed base properties for this single device only.
                StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl, refreshSmartData);

                StorageDetectionEngine.SelectProbeStrategy(device);
            }

            if (!device.IsFiltered)
            {
                StorageProbeDispatcher.Probe(device, ioControl, refreshSmartData);
            }
        }

        /// <summary>
        /// Checks whether the disk has a compatible initialized probe plan.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// Whether the probe plan can be reused.
        /// </returns>
        internal static bool CanUseCachedProbePlanForRefresh(StorageDevice device)
        {
            var plan = device != null ? device.ProbePlan : null;

            return plan != null && plan.IsInitialized && plan.IsCompatibleWith(device);
        }

        /// <summary>
        /// Resets volatile probe data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        internal static void ResetVolatileProbeData(StorageDevice device)
        {
            device.SupportsSmart            = false;
            device.SmartVersionRaw          = 0;
            device.PredictsFailure          = null;
            device.PredictFailureVendorData = Array.Empty<byte>();
            device.SmartAttributes          = new List<SmartAttributeEntry>();
            device.SmartAttributeProfile    = SmartAttributeProfile.Unknown;
            device.ProbeTrace               = new List<string>();
            device.Nvme                     = new StorageNvmeInfo();
            device.CapacitySource           = string.Empty;
        }

        /// <summary>
        /// Copies the current media-watch devices.
        /// </summary>
        /// <param name="previous">The previous media-watch devices.</param>
        /// <param name="current">The newly detected media-watch devices.</param>
        /// <param name="platform">The platform that identifies media-watch candidates.</param>
        /// <returns>The cloned devices to continue polling.</returns>
        internal static List<StorageDevice> MergeMediaWatchDevicesForMonitoring(List<StorageDevice> previous,
            List<StorageDevice> current, IStoragePlatform platform)
        {
            if (!OS.IsLinux())
            {
                return StorageDeviceCloneHelper.CloneList(current);
            }

            var result = new List<StorageDevice>();
            var keys   = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddMediaWatchDevices(result, keys, current , platform);
            AddMediaWatchDevices(result, keys, previous, platform);

            return result;
        }

        /// <summary>
        /// Clones media-watch candidates whose identities are new to the list.
        /// </summary>
        /// <param name="result">The collection receiving the clones.</param>
        /// <param name="keys">The device identities already in the collection.</param>
        /// <param name="devices">The devices to check.</param>
        /// <param name="platform">The platform that identifies media-watch candidates.</param>
        internal static void AddMediaWatchDevices(List<StorageDevice> result, HashSet<string> keys,
            List<StorageDevice> devices, IStoragePlatform platform)
        {
            if (result == null || keys == null || devices == null)
            {
                return;
            }

            // Add each media-watch candidate once per stable identity.
            foreach (var device in devices)
            {
                if (!platform.IsMediaWatchCandidate(device))
                {
                    continue;
                }

                var key = GetMediaWatchKey(device);

                if (string.IsNullOrWhiteSpace(key) || keys.Contains(key))
                {
                    continue;
                }

                // Clone the candidate so the monitor cannot mutate the primary discovery result.
                keys.Add(key);
                result.Add(StorageDeviceCloneHelper.Clone(device));
            }
        }

        /// <summary>
        /// Selects a disk identity or path for media-watch de-duplication.
        /// </summary>
        /// <param name="device">The disk to identify.</param>
        /// <returns>The device key, or an empty string when no identity is available.</returns>
        internal static string GetMediaWatchKey(StorageDevice device)
        {
            if (device == null)
            {
                return string.Empty;
            }

            var key = StorageDeviceIdentityMatcher.GetStableKey(device);

            if (!string.IsNullOrWhiteSpace(key))
            {
                return key;
            }

            if (!string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return device.DevicePath;
            }

            if (!string.IsNullOrWhiteSpace(device.AlternateDevicePath))
            {
                return device.AlternateDevicePath;
            }

            return device.DeviceInstanceID ?? string.Empty;
        }

        /// <summary>
        /// Compares reported media states by device identity.
        /// </summary>
        /// <param name="left">The first state snapshot.</param>
        /// <param name="right">The second state snapshot.</param>
        /// <returns>
        /// Whether both snapshots contain the same keys and values.
        /// </returns>
        internal static bool MediaStateDictionariesEqual(Dictionary<string, bool?> left, Dictionary<string, bool?> right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left == null || right == null)
            {
                return false;
            }

            if (left.Count != right.Count)
            {
                return false;
            }

            // Compare each device's state, distinguishing unknown media from absent media.
            foreach (var pair in left)
            {
                if (!right.TryGetValue(pair.Key, out var otherValue))
                {
                    return false;
                }

                if (pair.Value != otherValue)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Retains a complete partition snapshot after an unsuccessful topology scan when disk identity is known.
        /// Disk number alone is not a stable identity after hotplug.
        /// </summary>
        /// <param name="previous">The last published devices.</param>
        /// <param name="current">The newly enumerated devices to update.</param>
        internal static void PreservePartitionSnapshotsOnFailure(
            IReadOnlyList<StorageDevice> previous, IReadOnlyList<StorageDevice> current)
        {
            // Restore the previous partition snapshot for each matching disk with a failed partition scan.
            foreach (var disk in current)
            {
                if (!disk.PartitionsAreStale)
                {
                    continue;
                }

                var earlier = previous.FirstOrDefault(old =>
                    !string.IsNullOrWhiteSpace(disk.DeviceInstanceID)
                 && !string.IsNullOrWhiteSpace(old.DeviceInstanceID)
                 && string.Equals(disk.DeviceInstanceID, old.DeviceInstanceID, StringComparison.OrdinalIgnoreCase));

                if (earlier == null && string.IsNullOrWhiteSpace(disk.DeviceInstanceID))
                {
                    earlier = previous.FirstOrDefault(old =>
                        !string.IsNullOrWhiteSpace(disk.DevicePath)
                     && !string.IsNullOrWhiteSpace(old.DevicePath)
                     && !disk.DevicePath.StartsWith(@"\\.\PhysicalDrive", StringComparison.OrdinalIgnoreCase)
                     && string.Equals(disk.DevicePath, old.DevicePath, StringComparison.OrdinalIgnoreCase));
                }

                if (earlier?.PartitionsLastReadUtc.HasValue == true)
                {
                    var saved = StorageDeviceCloneHelper.Clone(earlier);

                    disk.Partitions            = saved.Partitions;
                    disk.PartitionsLastReadUtc = saved.PartitionsLastReadUtc;
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Ensures monitoring started.
        /// </summary>
        [ExcludeFromCodeCoverage]
        private void EnsureMonitoringStarted()
        {
            // Recheck worker state until monitoring starts or no subscribers request it.
            while (true)
            {
                Thread messageLoopThread;
                Thread rescanThread;
                Thread mediaWatchThread;

                lock (_syncRoot)
                {
                    if (!ShouldKeepMonitoringAliveLocked())
                    {
                        return;
                    }

                    if (_monitoringStarted && !_monitoringStopping)
                    {
                        return;
                    }

                    if (_monitoringStopping)
                    {
                        CaptureMonitoringThreadsLocked(out messageLoopThread, out rescanThread, out mediaWatchThread);
                    }
                    else
                    {
                        StartMonitoringLocked();

                        return;
                    }
                }

                WaitForMonitoringThreads(messageLoopThread, rescanThread, mediaWatchThread);

                lock (_syncRoot)
                {
                    CompleteMonitoringStopLocked();
                }
            }
        }

        /// <summary>
        /// Starts monitoring locked.
        /// </summary>
        [ExcludeFromCodeCoverage]
        private void StartMonitoringLocked()
        {
            _monitoringStopping = false;

            _monitoringStopSignal.Reset();

            //Get the initial storage state before starting the monitoring threads, so that we have a baseline for change detection and can populate the media watch state
            EnumerateStorageState(_excludeUsbDevices, out var initialVisibleDisks, out var initialMediaWatchDevices, out var initialMediaStates);

            _currentDisks         = StorageDeviceCloneHelper.CloneList(initialVisibleDisks);
            _mediaWatchDevices    = StorageDeviceCloneHelper.CloneList(initialMediaWatchDevices);
            _removableMediaStates = initialMediaStates;

            //Start rescan thread, which rescans the storage state when signaled by the message loop thread or media watch loop
            _rescanThread = new Thread(RescanLoop)
            {
                IsBackground = true,
                Name         = $"{nameof(Storage)}.{nameof(RescanLoop)}"
            };

            _rescanThread.Start();

            // Listen for platform notifications on a dedicated worker.
            _messageLoopThread = new Thread(() => _platform.WatchDeviceChanges(_monitoringStopSignal, _rescanSignal))
            {
                IsBackground = true,
                Name         = $"{nameof(Storage)}.{nameof(IStoragePlatform.WatchDeviceChanges)}"
            };

            _messageLoopThread.Start();

            //Start the media watch loop thread, which periodically checks for removable media state changes and signals rescans.
            //This is required on Linux as well, because some SD/MMC/card-reader stacks keep the same block-device topology while the medium changes.
            _mediaWatchThread = new Thread(MediaWatchLoop)
            {
                IsBackground = true,
                Name         = $"{nameof(Storage)}.{nameof(MediaWatchLoop)}"
            };

            _mediaWatchThread.Start();

            _monitoringStarted = true;
        }

        /// <summary>
        /// Stops monitoring if unused.
        /// </summary>
        [ExcludeFromCodeCoverage]
        private void StopMonitoringIfUnused()
        {
            Thread messageLoopThread;
            Thread rescanThread;
            Thread mediaWatchThread;

            lock (_syncRoot)
            {
                if (ShouldKeepMonitoringAliveLocked())
                {
                    return;
                }

                RequestMonitoringStopLocked(out messageLoopThread, out rescanThread, out mediaWatchThread);
            }

            WaitForMonitoringThreads(messageLoopThread, rescanThread, mediaWatchThread);

            lock (_syncRoot)
            {
                CompleteMonitoringStopLocked();
            }
        }

        /// <summary>
        /// Checks whether subscribers or an explicit request still need the workers.
        /// </summary>
        /// <returns>
        /// Whether monitoring is requested.
        /// </returns>
        [ExcludeFromCodeCoverage]
        private bool ShouldKeepMonitoringAliveLocked()
        {
            return _devicesChanged != null || _explicitMonitoringStarted;
        }

        /// <summary>
        /// Captures the workers, then signals them to stop if monitoring is active.
        /// </summary>
        /// <param name="messageLoopThread">Receives the notification worker.</param>
        /// <param name="rescanThread">Receives the rescan worker.</param>
        /// <param name="mediaWatchThread">Receives the media polling worker.</param>
        [ExcludeFromCodeCoverage]
        private void RequestMonitoringStopLocked(out Thread messageLoopThread, out Thread rescanThread, out Thread mediaWatchThread)
        {
            CaptureMonitoringThreadsLocked(out messageLoopThread, out rescanThread, out mediaWatchThread);

            if (!_monitoringStarted || _monitoringStopping)
            {
                return;
            }

            _monitoringStopping = true;

            _monitoringStopSignal.Set();
            _rescanSignal.Set();
            _partitionRefreshScheduleSignal.Set();

            _platform.WakeDeviceChangeMonitor();
        }

        /// <summary>
        /// Copies the current worker references.
        /// </summary>
        /// <param name="messageLoopThread">Receives the notification worker.</param>
        /// <param name="rescanThread">Receives the rescan worker.</param>
        /// <param name="mediaWatchThread">Receives the media polling worker.</param>
        [ExcludeFromCodeCoverage]
        private void CaptureMonitoringThreadsLocked(out Thread messageLoopThread, out Thread rescanThread, out Thread mediaWatchThread)
        {
            messageLoopThread = _messageLoopThread;
            rescanThread      = _rescanThread;
            mediaWatchThread  = _mediaWatchThread;
        }

        /// <summary>
        /// Clears the stopped session's state flags plus worker references.
        /// </summary>
        [ExcludeFromCodeCoverage]
        private void CompleteMonitoringStopLocked()
        {
            if (!_monitoringStopping)
            {
                return;
            }

            _monitoringStarted  = false;
            _monitoringStopping = false;

            _messageLoopThread = null;
            _rescanThread      = null;
            _mediaWatchThread  = null;
        }

        /// <summary>
        /// Joins the three monitoring workers.
        /// </summary>
        /// <param name="messageLoopThread">The notification worker.</param>
        /// <param name="rescanThread">The rescan worker.</param>
        /// <param name="mediaWatchThread">The media polling worker.</param>
        [ExcludeFromCodeCoverage]
        private static void WaitForMonitoringThreads(Thread messageLoopThread, Thread rescanThread, Thread mediaWatchThread)
        {
            WaitForMonitoringThread(messageLoopThread);
            WaitForMonitoringThread(rescanThread);
            WaitForMonitoringThread(mediaWatchThread);
        }

        /// <summary>
        /// Joins a running worker up to the stop timeout.
        /// </summary>
        /// <param name="thread">The worker, or null. The calling worker cannot join itself.</param>
        [ExcludeFromCodeCoverage]
        private static void WaitForMonitoringThread(Thread thread)
        {
            if (thread == null || !thread.IsAlive || ReferenceEquals(Thread.CurrentThread, thread))
            {
                return;
            }

            thread.Join(MonitoringThreadStopTimeoutMilliseconds);
        }

        /// <summary>
        /// Wakes the rescan worker.
        /// </summary>
        [ExcludeFromCodeCoverage]
        private void QueueRescan()
        {
            _rescanSignal.Set();
        }

        /// <summary>
        /// Polls removable-media states until shutdown.
        /// </summary>
        [ExcludeFromCodeCoverage]
        private void MediaWatchLoop()
        {
            // Poll removable-media state until shutdown.
            while (!_monitoringStopSignal.WaitOne(0))
            {
                var delay = MediaWatchLoopDelay;

                if (_monitoringStopSignal.WaitOne(delay))
                {
                    return;
                }

                try
                {
                    if (CheckForRemovableMediaStateChanges())
                    {
                        QueueRescan();
                    }
                }
                catch
                {
                }
            }
        }

        /// <summary>
        /// Checks for a removable-media change under the scan lock.
        /// </summary>
        /// <returns>
        /// Whether media presence changed.
        /// </returns>
        private bool CheckForRemovableMediaStateChanges()
        {
            lock (_scanRoot)
            {
                return CheckForRemovableMediaStateChangesCore();
            }
        }

        /// <summary>
        /// Compares removable-media states using one captured USB-exclusion setting under the scan lock.
        /// </summary>
        /// <returns>Whether the permitted devices' media states changed.</returns>
        private bool CheckForRemovableMediaStateChangesCore()
        {
            List<StorageDevice> snapshot;
            Dictionary<string, bool?> previousStates;
            bool excludeUsbDevices;

            lock (_syncRoot)
            {
                snapshot          = StorageDeviceCloneHelper.CloneList(_mediaWatchDevices);
                previousStates    = new Dictionary<string, bool?>(_removableMediaStates, StringComparer.OrdinalIgnoreCase);
                excludeUsbDevices = _excludeUsbDevices;
            }

            if (excludeUsbDevices)
            {
                snapshot.RemoveAll(UsbStorageDeviceIdentifier.IsUsbDevice);
            }

            var  currentStates = StorageMediaPresenceMonitor.BuildStateSnapshot(snapshot, _platform);
            bool changed       = !MediaStateDictionariesEqual(previousStates, currentStates);

            if (changed)
            {
                lock (_syncRoot)
                {
                    _removableMediaStates = currentStates;
                }
            }

            return changed;
        }

        /// <summary>
        /// Handles topology signals plus scheduled partition checks until shutdown.
        /// </summary>
        [ExcludeFromCodeCoverage]
        private void RescanLoop()
        {
            WaitHandle[] waitHandles =
            {
                _rescanSignal,
                _monitoringStopSignal,
                _partitionRefreshScheduleSignal
            };

            DateTime nextPartitionRefreshUtc = GetNextPartitionRefreshUtc();

            // Process rescan requests until shutdown and debounce each request before rediscovering topology.
            while (true)
            {
                int timeout = nextPartitionRefreshUtc == DateTime.MaxValue
                    ? Timeout.Infinite
                    : Math.Max(0, (int)Math.Min(int.MaxValue, (nextPartitionRefreshUtc - DateTime.UtcNow).TotalMilliseconds));

                int signal = WaitHandle.WaitAny(waitHandles, timeout);

                if (signal == 1)
                {
                    return;
                }

                if (signal == 2)
                {
                    nextPartitionRefreshUtc = GetNextPartitionRefreshUtc();
                    continue;
                }

                if (signal == WaitHandle.WaitTimeout)
                {
                    try
                    {
                        HandlePartitionRefresh();
                    }
                    catch
                    {
                        // A transient partition query must not stop device monitoring.
                    }

                    nextPartitionRefreshUtc = GetNextPartitionRefreshUtc();
                    continue;
                }

                if (_monitoringStopSignal.WaitOne(250))
                {
                    return;
                }

                // Drain additional rescan requests from the current notification burst.
                while (_rescanSignal.WaitOne(0))
                {
                }

                try
                {
                    HandleStorageTopologyChanged();
                }
                catch
                {
                    // Monitoring remains alive after a transient enumeration failure.
                }

                nextPartitionRefreshUtc = GetNextPartitionRefreshUtc();

                if (_monitoringStopSignal.WaitOne(0))
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Calculates the next scheduled partition check from the current interval.
        /// </summary>
        /// <returns>The next UTC check time, or <see cref="DateTime.MaxValue"/> when disabled.</returns>
        private DateTime GetNextPartitionRefreshUtc()
        {
            TimeSpan interval = PartitionRefreshInterval;

            return !OS.IsWindows() || interval == TimeSpan.Zero
                 ? DateTime.MaxValue
                 : DateTime.UtcNow.Add(interval);
        }

        /// <summary>
        /// Refreshes the monitored partition snapshots from current volume data.
        /// </summary>
        private void HandlePartitionRefresh()
        {
            lock (_scanRoot)
            {
                HandlePartitionRefreshCore();
            }
        }

        /// <summary>
        /// Refreshes the monitored partition snapshots from current volume data.
        /// </summary>
        private void HandlePartitionRefreshCore()
        {
            if (!OS.IsWindows())
            {
                return;
            }

            List<StorageDevice> previous;
            bool excludeUsbDevices;

            lock (_syncRoot)
            {
                previous = StorageDeviceCloneHelper.CloneList(_currentDisks);

                excludeUsbDevices = _excludeUsbDevices;
            }

            var current = StorageDeviceCloneHelper.CloneList(previous);

            if (excludeUsbDevices)
            {
                current.RemoveAll(UsbStorageDeviceIdentifier.IsUsbDevice);
            }

            var ioControl = _platform.CreateIoControl();

            var volumeExtents = new WindowsVolumeExtentMap(ioControl);

            if (ioControl is WindowsStorageIoControl windowsIo)
            {
                // Associate each monitored disk's alternate paths with its device identity.
                foreach (var disk in current)
                {
                    windowsIo.RegisterDeviceAliases(disk);
                }
            }

            // Refresh each disk's partitions unless its power state is off.
            foreach (var disk in current)
            {
                if (disk.IsDevicePowerOn == false)
                {
                    continue;
                }

                StoragePartitionReader.PopulatePartitions(disk, ioControl, volumeExtents, !excludeUsbDevices);
            }

            var diff = StorageDeviceDiffBuilder.Build(previous, current);

            lock (_syncRoot)
            {
                _currentDisks = StorageDeviceCloneHelper.CloneList(current);
            }

            if (diff.HasChanges)
            {
                _devicesChanged?.Invoke(null, diff);
            }
        }

        /// <summary>
        /// Handles storage topology changed notifications.
        /// </summary>
        private void HandleStorageTopologyChanged()
        {
            lock (_scanRoot)
            {
                HandleStorageTopologyChangedCore();
            }
        }

        /// <summary>
        /// Handles storage topology changed notifications.
        /// </summary>
        private void HandleStorageTopologyChangedCore()
        {
            List<StorageDevice> previous;
            List<StorageDevice> previousMediaWatchDevices;
            bool excludeUsbDevices;

            lock (_syncRoot)
            {
                // Clone the previous state to avoid holding the lock during the
                // potentially long enumeration and diffing operations.
                previous                  = StorageDeviceCloneHelper.CloneList(_currentDisks);
                previousMediaWatchDevices = StorageDeviceCloneHelper.CloneList(_mediaWatchDevices);
                excludeUsbDevices         = _excludeUsbDevices;
            }

            // Get the new state.
            EnumerateStorageState(excludeUsbDevices, out var current, out var mediaWatchDevices, out var mediaStates);

            PreservePartitionSnapshotsOnFailure(previous, current);

            var mergedMediaWatchDevices = MergeMediaWatchDevicesForMonitoring(previousMediaWatchDevices, mediaWatchDevices, _platform);

            if (excludeUsbDevices)
            {
                mergedMediaWatchDevices.RemoveAll(UsbStorageDeviceIdentifier.IsUsbDevice);
            }

            var mergedMediaStates = OS.IsLinux()
                ? StorageMediaPresenceMonitor.BuildStateSnapshot(mergedMediaWatchDevices, _platform)
                : mediaStates;

            // Build the difference between the previous and current state.
            var diff = StorageDeviceDiffBuilder.Build(previous, current);

            if (OS.IsWindows())
            {
                var changedTopology = diff.Added.Concat(diff.Removed).ToList();

                // Include each updated disk whose native disk number changed.
                foreach (var disk in diff.Updated)
                {
                    var earlier = previous.FirstOrDefault(old =>
                        !string.IsNullOrWhiteSpace(disk.DeviceInstanceID)
                     && string.Equals(old.DeviceInstanceID, disk.DeviceInstanceID, StringComparison.OrdinalIgnoreCase));

                    if (earlier != null && earlier.StorageDeviceNumber != disk.StorageDeviceNumber)
                    {
                        changedTopology.Add(disk);
                    }
                }

                if (changedTopology.Count != 0)
                {
                    _platform.ClearDeviceOpenCooldowns(changedTopology);
                    _rescanSignal.Set();
                }
            }

            lock (_syncRoot)
            {
                _currentDisks         = StorageDeviceCloneHelper.CloneList(current);
                _mediaWatchDevices    = StorageDeviceCloneHelper.CloneList(mergedMediaWatchDevices);
                _removableMediaStates = mergedMediaStates;
            }

            // Raise change event, if there are any changes.
            if (diff.HasChanges)
            {
                _devicesChanged?.Invoke(null, diff);
            }
        }

        /// <inheritdoc/>
        IReadOnlyList<StorageDevice> IStorageDeviceAccess.GetDisks()
        {
            return GetDisks();
        }

        /// <inheritdoc/>
        IReadOnlyList<StoragePool> IStorageDeviceAccess.GetStoragePools(IReadOnlyList<StorageDevice> disks)
        {
            return GetStoragePools(disks);
        }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when the set of available storage devices changes.
        /// </summary>
        /// <remarks>Subscribe to this event to be notified when storage devices are added or removed.<br/>
        /// The event provides information about the change through the <see cref="StorageDevicesChangedEventArgs"/> parameter.</remarks>
        public event EventHandler<StorageDevicesChangedEventArgs> DevicesChanged
        {
            add
            {
                if (value == null)
                {
                    return;
                }

                lock (_syncRoot)
                {
                    if (_disposed)
                    {
                        throw new ObjectDisposedException(nameof(StorageRuntime));
                    }

                    _devicesChanged += value;
                }

                EnsureMonitoringStarted();
            }
            remove
            {
                if (value == null)
                {
                    return;
                }

                lock (_syncRoot)
                {
                    _devicesChanged -= value;
                }

                StopMonitoringIfUnused();
            }
        }

        #endregion
    }
}
