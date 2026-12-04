// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Logging;
using BlackSharp.Core.Numerics;
using BlackSharp.Driver.Configuration;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Diagnostics;
using BlackSharp.Hardware.Internal;
using BlackSharp.Hardware.Models;
using BlackSharp.Hardware.Reporting;
using BlackSharp.Hardware.SMBIOS.Reader;
using System.Diagnostics;
using System.Globalization;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.HardwareMonitor>;

namespace BlackSharp.Hardware
{
    /// <summary>
    /// Monitors hardware state and reports relevant changes.
    /// </summary>
    public sealed class HardwareMonitor : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes static state for the <see cref="HardwareMonitor"/> type.
        /// </summary>
        static HardwareMonitor()
        {
            var maxParallel = Environment.ProcessorCount;

            s_maximumParallelDiscoveryProviderCount      = maxParallel;
            s_maximumParallelProviderInitializationCount = maxParallel;
            s_maximumParallelRefreshHardwareCount        = maxParallel;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareMonitor"/> class.
        /// </summary>
        /// <param name="registrations">The registrations used by the operation.</param>
        /// <param name="driverOptions">The driver options used by the operation.</param>
        /// <param name="rediscoveryInterval">The rediscovery interval used by the operation.</param>
        /// <param name="providerRediscoveryIntervals">Periodic rediscovery overrides by provider name.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="registrations"/> is <see langword="null"/>.
        /// </exception>
        internal HardwareMonitor(
            IReadOnlyList<HardwareMonitorProviderRegistration> registrations,
            DriverOptions driverOptions,
            TimeSpan rediscoveryInterval,
            IReadOnlyDictionary<string, TimeSpan> providerRediscoveryIntervals)
        {
            _registrations = registrations ?? throw new ArgumentNullException(nameof(registrations));
            _driverOptions = driverOptions ?? throw new ArgumentNullException(nameof(driverOptions));

            ValidateRediscoveryInterval(rediscoveryInterval);

            _rediscoveryInterval          = rediscoveryInterval;
            _providerRediscoveryIntervals = providerRediscoveryIntervals;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of maximum parallel discovery provider count.
        /// </summary>
        private static readonly int     s_maximumParallelDiscoveryProviderCount;

        /// <summary>
        /// Defines the expected size of maximum parallel provider initialization count.
        /// </summary>
        private static readonly int     s_maximumParallelProviderInitializationCount;

        /// <summary>
        /// Defines the expected size of maximum parallel refresh hardware count.
        /// </summary>
        private static readonly int     s_maximumParallelRefreshHardwareCount;

        /// <summary>
        /// Defines the default rediscovery interval.
        /// </summary>
        public static readonly TimeSpan DefaultRediscoveryInterval = TimeSpan.FromSeconds(2);

        /// <summary>
        /// Stores the shared maximum rediscovery interval state used across component instances.
        /// </summary>
        public static readonly TimeSpan MaximumRediscoveryInterval = TimeSpan.FromMilliseconds(uint.MaxValue - 1D);

        /// <summary>
        /// Stores the shared minimum rediscovery interval state used across component instances.
        /// </summary>
        public static readonly TimeSpan MinimumRediscoveryInterval = TimeSpan.FromMilliseconds(100);

        /// <summary>
        /// Defines the expected size of minimum parallel discovery provider count.
        /// </summary>
        private const int MinimumParallelDiscoveryProviderCount      = 2;

        /// <summary>
        /// Defines the expected size of minimum parallel provider initialization count.
        /// </summary>
        private const int MinimumParallelProviderInitializationCount = 2;

        /// <summary>
        /// Defines the expected size of minimum parallel refresh hardware count.
        /// </summary>
        private const int MinimumParallelRefreshHardwareCount        = 2;

        /// <summary>
        /// Stores the driver options state associated with this instance.
        /// </summary>
        private readonly DriverOptions                                      _driverOptions;

        /// <summary>
        /// Stores the explicit rediscovery requests state associated with this instance.
        /// </summary>
        private readonly Queue<TaskCompletionSource<bool>>                  _explicitRediscoveryRequests = new();

        /// <summary>
        /// Stores the known hardware entries used by this component.
        /// </summary>
        private readonly List<IHardware>                                    _hardware                    = new();

        /// <summary>
        /// Stores the latest refresh revision of each live top-level hardware instance.
        /// </summary>
        private readonly Dictionary<IHardware, long>                        _hardwareRefreshRevisions    = new(HardwareReferenceComparer.Instance);

        /// <summary>
        /// Stores the last refresh revision assigned by this monitor.
        /// </summary>
        private long                                                        _hardwareRefreshRevision;

        /// <summary>
        /// Stores the known provider diagnostics entries used by this component.
        /// </summary>
        private readonly List<HardwareProviderDiagnostic>                   _providerDiagnostics         = new();

        /// <summary>
        /// Stores the known providers entries used by this component.
        /// </summary>
        private readonly List<HardwareProviderState>                        _providers                   = new();

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                                             _rediscoveryRequestSyncRoot  = new();

        /// <summary>
        /// Stores the known registrations entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<HardwareMonitorProviderRegistration> _registrations;

        /// <summary>
        /// Stores fixed interval overrides for registered providers.
        /// </summary>
        private readonly IReadOnlyDictionary<string, TimeSpan>              _providerRediscoveryIntervals;

        /// <summary>
        /// Holds the initialized providers eligible for periodic rediscovery.
        /// </summary>
        private HardwareProviderState[]                                     _periodicRediscoveryProviders = Array.Empty<HardwareProviderState>();

        /// <summary>
        /// Synchronizes reads and writes of the default rediscovery interval.
        /// </summary>
        private readonly object                                             _rediscoveryScheduleSyncRoot = new();

        /// <summary>
        /// Stores the rediscovery worker signal state associated with this instance.
        /// </summary>
        private readonly AutoResetEvent                                     _rediscoveryWorkerSignal     = new(false);

        /// <summary>
        /// Stores the refresh semaphore state associated with this instance.
        /// </summary>
        private readonly SemaphoreSlim                                      _refreshSemaphore            = new(1, 1);

        /// <summary>
        /// Stores the timing diagnostics state associated with this instance.
        /// </summary>
        private readonly HardwareMonitorTimingDiagnostic                    _timingDiagnostics           = new();

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private volatile bool                           _disposed;

        /// <summary>
        /// Stores the driver state associated with this instance.
        /// </summary>
        private DriverDevice                            _driver;

        /// <summary>
        /// Stores the last driver open duration milliseconds state associated with this instance.
        /// </summary>
        private long?                                   _lastDriverOpenDurationMilliseconds;

        /// <summary>
        /// Stores diagnostics captured around the last driver open attempt.
        /// </summary>
        private DriverOpenDiagnostic                    _lastDriverOpenDiagnostic;

        /// <summary>
        /// Stores the last report build duration milliseconds state associated with this instance.
        /// </summary>
        private long                                    _lastReportBuildDurationMilliseconds = -1;

        /// <summary>
        /// Stores the last refresh duration milliseconds state associated with this instance.
        /// </summary>
        private long                                    _lastRefreshDurationMilliseconds = -1;

        private int                                     _lastRefreshParallelism;

        /// <summary>
        /// Stores the known refresh operations entries used by this component.
        /// </summary>
        private IReadOnlyList<HardwareRefreshOperation> _refreshOperations;

        private TimeSpan                                _rediscoveryInterval;

        /// <summary>
        /// Stores the rediscovery thread state associated with this instance.
        /// </summary>
        private Thread                                  _rediscoveryThread;

        /// <summary>
        /// Stores the requested rediscovery pending state associated with this instance.
        /// </summary>
        private int                                     _requestedRediscoveryPending;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the driver error.
        /// </summary>
        public string DriverError { get; private set; } = string.Empty;

        /// <summary>
        /// Gets or sets the rediscovery interval.
        /// </summary>
        public TimeSpan RediscoveryInterval
        {
            get
            {
                lock (_rediscoveryScheduleSyncRoot)
                {
                    return _rediscoveryInterval;
                }
            }
            set
            {
                ValidateRediscoveryInterval(value);

                lock (_rediscoveryScheduleSyncRoot)
                {
                    ThrowIfDisposed();

                    _rediscoveryInterval = value;
                }

                SignalRediscoveryWorker();
            }
        }

        /// <summary>
        /// Gets the hardware associated with this instance.
        /// </summary>
        public IReadOnlyList<IHardware> Hardware
        {
            get
            {
                ThrowIfDisposed();

                _refreshSemaphore.Wait();

                try
                {
                    ThrowIfDisposed();

                    return _hardware.ToArray();
                }
                finally
                {
                    _refreshSemaphore.Release();
                }
            }
        }

        /// <summary>
        /// Gets the last refresh duration milliseconds.
        /// </summary>
        public long? LastRefreshDurationMilliseconds
        {
            get
            {
                ThrowIfDisposed();

                var duration = Interlocked.Read(ref _lastRefreshDurationMilliseconds);

                if (duration < 0)
                {
                    return null;
                }

                return duration;
            }
        }

        /// <summary>
        /// Gets the last report build duration milliseconds.
        /// </summary>
        public long? LastReportBuildDurationMilliseconds
        {
            get
            {
                ThrowIfDisposed();

                var duration = Interlocked.Read(ref _lastReportBuildDurationMilliseconds);

                if (duration < 0)
                {
                    return null;
                }

                return duration;
            }
        }

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the hardware component.
        /// </summary>
        /// <returns>The value produced by create.</returns>
        public static HardwareMonitorBuilder Create()
        {
            return new HardwareMonitorBuilder();
        }

        /// <summary>
        /// Gets the latest diagnostic results for registered hardware providers.
        /// </summary>
        /// <returns>A snapshot of the provider results in registration order.</returns>
        public IReadOnlyList<HardwareProviderDiagnosticSnapshot> GetProviderDiagnostics()
        {
            ThrowIfDisposed();
            _refreshSemaphore.Wait();

            try
            {
                ThrowIfDisposed();

                return _providerDiagnostics.Select(diagnostic => new HardwareProviderDiagnosticSnapshot
                {
                    Name                    = diagnostic.Name,
                    WasSkipped              = diagnostic.WasSkipped,
                    InitializationSucceeded = diagnostic.LastInitializationSucceeded,
                    DiscoverySucceeded      = diagnostic.LastDiscoverySucceeded,
                    HardwareCount           = diagnostic.LastHardwareCount,
                    Error                   = diagnostic.LastDiscoverySucceeded == false
                        ? diagnostic.LastDiscoveryError
                        : diagnostic.LastInitializationError,
                    LastAttemptUtc          = diagnostic.LastDiscoveryTimestampUtc
                        ?? diagnostic.LastInitializationTimestampUtc,
                }).ToArray();
            }
            finally
            {
                _refreshSemaphore.Release();
            }
        }

        /// <summary>
        /// Retrieves report.
        /// </summary>
        /// <returns>The requested report.</returns>
        public string GetReport()
        {
            return GetReport(true);
        }

        /// <summary>
        /// Retrieves report.
        /// </summary>
        /// <param name="includeSMBIOSData">The include SMBIOS data used by the operation.</param>
        /// <returns>The requested report.</returns>
        public string GetReport(bool includeSMBIOSData)
        {
            ThrowIfDisposed();

            _refreshSemaphore.Wait();

            try
            {
                ThrowIfDisposed();

                return BuildReport(includeSMBIOSData);
            }
            finally
            {
                _refreshSemaphore.Release();
            }
        }

        /// <summary>
        /// Retrieves report async.
        /// </summary>
        /// <returns>The requested report async.</returns>
        public Task<string> GetReportAsync()
        {
            return GetReportAsync(CancellationToken.None);
        }

        /// <summary>
        /// Retrieves report async.
        /// </summary>
        /// <param name="includeSMBIOSData">The include SMBIOS data used by the operation.</param>
        /// <returns>The requested report async.</returns>
        public Task<string> GetReportAsync(bool includeSMBIOSData)
        {
            return GetReportAsync(includeSMBIOSData, CancellationToken.None);
        }

        /// <summary>
        /// Retrieves report async.
        /// </summary>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>The requested report async.</returns>
        public async Task<string> GetReportAsync(CancellationToken cancellationToken)
        {
            return await GetReportAsync(true, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Retrieves report async.
        /// </summary>
        /// <param name="includeSMBIOSData">The include SMBIOS data used by the operation.</param>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>The requested report async.</returns>
        public async Task<string> GetReportAsync(bool includeSMBIOSData, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();

            await _refreshSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                ThrowIfDisposed();

                return await Task.Run(() => BuildReport(includeSMBIOSData), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _refreshSemaphore.Release();
            }
        }

        /// <summary>
        /// Refreshes and get report async.
        /// </summary>
        /// <param name="includeSMBIOSData">The include SMBIOS data used by the operation.</param>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>The value produced by refresh and get report async.</returns>
        public async Task<string> RefreshAndGetReportAsync(bool includeSMBIOSData, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            await _refreshSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            (string Report, IReadOnlyList<HardwareChangedEventArgs<IHardware>> Changes) result;

            try
            {
                ThrowIfDisposed();

                // Refresh and report construction share one serialized snapshot so the report cannot combine sensor
                // values from before and after a concurrent refresh.
                result = await Task.Run(
                    () =>
                    {
                        var changes = RefreshHardware(null);
                        var report  = BuildReport(includeSMBIOSData);

                        return (Report: report, Changes: changes);
                    },
                    cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _refreshSemaphore.Release();
            }

            // Event handlers run after releasing the refresh semaphore; application callbacks must not block every
            // other monitoring operation or re-enter the protected snapshot.
            RaiseHardwareChanged(result.Changes);

            return result.Report;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            StopRediscoveryWorker();

            _refreshSemaphore.Wait();

            try
            {
                DisposeHardware();

                DisposeProviders();

                _driver?.Dispose();

                _driver = null;
            }
            finally
            {
                _refreshSemaphore.Release();

                _refreshSemaphore       .Dispose();
                _rediscoveryWorkerSignal.Dispose();
            }
        }

        /// <summary>
        /// Processes rediscover for the hardware component.
        /// </summary>
        public void Rediscover()
        {
            RediscoverAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Processes rediscover async for the hardware component.
        /// </summary>
        /// <returns>The value produced by rediscover async.</returns>
        public Task RediscoverAsync()
        {
            return RediscoverAsync(CancellationToken.None);
        }

        /// <summary>
        /// Processes rediscover async for the hardware component.
        /// </summary>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>The value produced by rediscover async.</returns>
        public async Task RediscoverAsync(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            if (Thread.CurrentThread == _rediscoveryThread)
            {
                RediscoverProvidersInBackground(force: true, periodicOnly: false);

                return;
            }

            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            lock (_rediscoveryRequestSyncRoot)
            {
                ThrowIfDisposed();

                _explicitRediscoveryRequests.Enqueue(completion);
            }

            SignalRediscoveryWorker();

            using (cancellationToken.Register(() => completion.TrySetCanceled()))
            {
                await completion.Task.ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Processes refresh for the hardware component.
        /// </summary>
        public void Refresh()
        {
            ThrowIfDisposed();

            _refreshSemaphore.Wait();

            IReadOnlyList<HardwareChangedEventArgs<IHardware>> changes;

            try
            {
                ThrowIfDisposed();

                changes = RefreshHardware(null);
            }
            finally
            {
                _refreshSemaphore.Release();
            }

            RaiseHardwareChanged(changes);
        }

        /// <summary>
        /// Refreshes only hardware that belongs to one of the requested categories.
        /// </summary>
        /// <param name="hardwareTypes">The hardware categories to refresh.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="hardwareTypes"/> is <see langword="null"/>.</exception>
        public void Refresh(IReadOnlyCollection<HardwareType> hardwareTypes)
        {
            if (hardwareTypes == null)
            {
                throw new ArgumentNullException(nameof(hardwareTypes));
            }

            ThrowIfDisposed();

            _refreshSemaphore.Wait();

            IReadOnlyList<HardwareChangedEventArgs<IHardware>> changes;

            try
            {
                ThrowIfDisposed();

                changes = RefreshHardware(new HashSet<HardwareType>(hardwareTypes));
            }
            finally
            {
                _refreshSemaphore.Release();
            }

            RaiseHardwareChanged(changes);
        }

        /// <summary>
        /// Refreshes async.
        /// </summary>
        /// <returns>The value produced by refresh async.</returns>
        public Task RefreshAsync()
        {
            return RefreshAsync(CancellationToken.None);
        }

        /// <summary>
        /// Refreshes async.
        /// </summary>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>The value produced by refresh async.</returns>
        public async Task RefreshAsync(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();

            await _refreshSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            IReadOnlyList<HardwareChangedEventArgs<IHardware>> changes;

            try
            {
                ThrowIfDisposed();

                changes = await Task.Run(() => RefreshHardware(null), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _refreshSemaphore.Release();
            }

            RaiseHardwareChanged(changes);
        }

        /// <summary>
        /// Asynchronously refreshes only hardware that belongs to one of the requested categories.
        /// </summary>
        /// <param name="hardwareTypes">The hardware categories to refresh.</param>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>A task that represents the categorized refresh operation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="hardwareTypes"/> is <see langword="null"/>.</exception>
        public async Task RefreshAsync(
            IReadOnlyCollection<HardwareType> hardwareTypes,
            CancellationToken cancellationToken)
        {
            if (hardwareTypes == null)
            {
                throw new ArgumentNullException(nameof(hardwareTypes));
            }

            ThrowIfDisposed();

            var requestedHardwareTypes = new HashSet<HardwareType>(hardwareTypes);

            await _refreshSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            IReadOnlyList<HardwareChangedEventArgs<IHardware>> changes;

            try
            {
                ThrowIfDisposed();

                changes = await Task.Run(
                    () => RefreshHardware(requestedHardwareTypes),
                    cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _refreshSemaphore.Release();
            }

            RaiseHardwareChanged(changes);
        }

        /// <summary>
        /// Captures the current top-level hardware order with the revision of each instance.
        /// </summary>
        /// <returns>The hardware entries in monitor order. Each entry refers to a live hardware object.</returns>
        /// <exception cref="ObjectDisposedException">Thrown when the monitor is disposed.</exception>
        public IReadOnlyList<HardwareRefreshEntry> GetHardwareRefreshSnapshot()
        {
            ThrowIfDisposed();

            _refreshSemaphore.Wait();

            try
            {
                ThrowIfDisposed();

                if (_hardware.Count == 0)
                {
                    return Array.Empty<HardwareRefreshEntry>();
                }

                var entries = new HardwareRefreshEntry[_hardware.Count];

                // Pair each root in the current hardware order with its most recent revision.
                for (int index = 0; index < entries.Length; ++index)
                {
                    var hardware = _hardware[index];

                    _hardwareRefreshRevisions.TryGetValue(hardware, out var revision);
                    entries[index] = new HardwareRefreshEntry(hardware, revision);
                }

                return entries;
            }
            finally
            {
                _refreshSemaphore.Release();
            }
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(IHardware hardware, IFanControl control)
        {
            return ExecuteFanControlWrite(hardware, control, null);
        }

        /// <summary>
        /// Attempts to set automatic fan control async.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public Task<bool> TrySetAutomaticFanControlAsync(
            IHardware hardware,
            IFanControl control,
            CancellationToken cancellationToken)
        {
            return ExecuteFanControlWriteAsync(hardware, control, null, cancellationToken);
        }

        /// <summary>
        /// Attempts to set manual fan duty percent.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDutyPercent(IHardware hardware, IFanControl control, int dutyPercent)
        {
            dutyPercent = MathEx.Clamp(dutyPercent, 0, 100);

            return ExecuteFanControlWrite(hardware, control, dutyPercent);
        }

        /// <summary>
        /// Attempts to set manual fan duty percent async.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public Task<bool> TrySetManualFanDutyPercentAsync(
            IHardware hardware,
            IFanControl control,
            int dutyPercent,
            CancellationToken cancellationToken)
        {
            dutyPercent = MathEx.Clamp(dutyPercent, 0, 100);

            return ExecuteFanControlWriteAsync(hardware, control, dutyPercent, cancellationToken);
        }

        /// <summary>
        /// Retrieves the drivers passive PCI SMBus inventory.
        /// </summary>
        /// <returns>The discovered PCI SMBus candidates, or an empty list when no driver is available.</returns>
        public IReadOnlyList<SMBusIdentificationResult> GetSMBusCandidateResults()
        {
            return _driver != null && _driver.TryGetSMBusCandidateResults(out var candidates, out _)
                 ? candidates
                 : Array.Empty<SMBusIdentificationResult>();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Gets the parallelism limit used for the last refresh, or zero if no refresh was scheduled.
        /// </summary>
        internal int LastRefreshParallelism => Volatile.Read(ref _lastRefreshParallelism);

        /// <summary>
        /// Processes open for the hardware component.
        /// </summary>
        internal void Open()
        {
            ThrowIfDisposed();

            _refreshSemaphore.Wait();

            var stopwatch = Stopwatch.StartNew();

            try
            {
                // Providers must be initialized before discovery because their diagnostics and driver requirements
                // determine which discovery paths are eligible.
                InitializeProviders();

                RediscoverProviders(force: true, rediscovery: false);
            }
            finally
            {
                stopwatch.Stop();

                _timingDiagnostics.LastOpenDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed);

                _refreshSemaphore.Release();
            }

            // Background rediscovery starts only after the initial hardware snapshot is complete.
            _periodicRediscoveryProviders = _providers
                .Where(provider => provider.Provider is IPeriodicHardwareRediscoveryProvider)
                .ToArray();

            StartRediscoveryWorker();
        }

        /// <summary>
        /// Validates rediscovery interval.
        /// </summary>
        /// <param name="interval">The interval used by the operation.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="interval"/> is outside the supported range.
        /// </exception>
        internal static void ValidateRediscoveryInterval(TimeSpan interval)
        {
            if (interval < TimeSpan.Zero
             || interval > MaximumRediscoveryInterval
             || (interval > TimeSpan.Zero && interval < MinimumRediscoveryInterval))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(interval),
                    "The rediscovery interval must be zero or between 100 milliseconds " +
                    "and 49.7 days.");
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves the logger owned by a provider or hardware assembly.
        /// </summary>
        /// <param name="assemblyName">The component assembly name.</param>
        /// <returns>The assembly's logger.</returns>
        private ILogger GetLogger(string assemblyName)
        {
            return HardwareAssemblyLogging.GetLogger(assemblyName);
        }

        /// <summary>
        /// Checks the logger threshold before formatting high-frequency diagnostic messages.
        /// </summary>
        /// <param name="logger">The destination logger.</param>
        /// <param name="level">The severity being considered.</param>
        /// <returns>Whether the message can be written.</returns>
        private static bool CanLog(ILogger logger, LogLevel level)
        {
            return logger != null
                && (logger is not Logger coreLogger
                 || (coreLogger.IsEnabled
                  && coreLogger.LogLevel != LogLevel.Disabled
                  && level >= coreLogger.LogLevel));
        }

        /// <summary>
        /// Adds provider.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        private void AddProvider(HardwareProviderState provider)
        {
            provider.RediscoveryRequested += OnProviderRediscoveryRequested;

            _providers.Add(provider);
            InvalidateRefreshOperations();
        }

        /// <summary>
        /// Builds report.
        /// </summary>
        /// <param name="includeSMBIOSData">The include SMBIOS data used by the operation.</param>
        /// <returns>The constructed report value.</returns>
        private string BuildReport(bool includeSMBIOSData)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                DriverDevice.RefreshOpenDiagnosticEvents(_lastDriverOpenDiagnostic);

                return HardwareReportBuilder.Build(
                    DriverError,
                    _hardware,
                    _driverOptions,
                    _driver,
                    _lastDriverOpenDiagnostic,
                    _providerDiagnostics,
                    _timingDiagnostics,
                    _lastDriverOpenDurationMilliseconds,
                    includeSMBIOSData ? CollectSMBIOSReportSection() : null);
            }
            finally
            {
                stopwatch.Stop();

                Interlocked.Exchange(
                    ref _lastReportBuildDurationMilliseconds,
                    TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed));
            }
        }

        /// <summary>
        /// Collects firmware data for the SMBIOS report section.
        /// </summary>
        /// <returns>The collected data or the error reported by the firmware reader.</returns>
        private static SMBIOSReportSection CollectSMBIOSReportSection()
        {
            try
            {
                return new SMBIOSReportSection(SMBIOSReaderFactory.Instance.GetSMBIOSData());
            }
            catch (Exception ex)
            {
                return new SMBIOSReportSection(ex);
            }
        }

        /// <summary>
        /// Processes compare hardware for the hardware component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>The value produced by compare hardware.</returns>
        private static int CompareHardware(IHardware left, IHardware right)
        {
            var typeComparison = left.HardwareType.CompareTo(right.HardwareType);

            if (typeComparison != 0)
            {
                return typeComparison;
            }

            var nameComparison = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);

            return nameComparison != 0
                 ? nameComparison
                 : StringComparer.OrdinalIgnoreCase.Compare(left.ID, right.ID);
        }

        /// <summary>
        /// Discovers provider hardware.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="rediscovery">The rediscovery used by the operation.</param>
        /// <returns>The value produced by discover provider hardware.</returns>
        private Dictionary<string, IHardware> DiscoverProviderHardware(HardwareProviderState provider, bool rediscovery)
        {
            var result = new Dictionary<string, IHardware>(StringComparer.OrdinalIgnoreCase);

            IReadOnlyList<IHardware> discovered;

            // Periodic providers may retain probe state and therefore get a dedicated rediscovery path.
            if (rediscovery
             && provider.Provider is IPeriodicHardwareRediscoveryProvider rediscoveryProvider)
            {
                discovered = rediscoveryProvider.RediscoverHardware();
            }
            else
            {
                discovered = provider.Provider.DiscoverHardware();
            }

            // Validate and deduplicate every discovered item before transferring it into provider ownership.
            foreach (var item in discovered)
            {
                // Invalid and duplicate instances must be disposed immediately because ownership was transferred here.
                if (item == null || string.IsNullOrWhiteSpace(item.ID))
                {
                    var logger = GetLogger(provider.Provider.GetType().Assembly.GetName().Name);

                    if (CanLog(logger, LogLevel.Warn))
                    {
                        logger.Log(LogLevel.Warn, provider.Name, "A discovered hardware item has no ID and was discarded.");
                    }

                    DisposeHardwareItem(item);
                    continue;
                }

                if (result.ContainsKey(item.ID))
                {
                    var logger = GetLogger(item.GetType().Assembly.GetName().Name);

                    if (CanLog(logger, LogLevel.Warn))
                    {
                        logger.Log(LogLevel.Warn, provider.Name, $"Duplicate hardware ID '{item.ID}' was discarded.");
                    }

                    DisposeHardwareItem(item);
                    continue;
                }

                result.Add(item.ID, item);
            }

            return result;
        }

        /// <summary>
        /// Processes dispose hardware for the hardware component.
        /// </summary>
        private void DisposeHardware()
        {
            foreach (var item in _hardware)
            {
                DisposeHardwareItem(item);
            }

            foreach (var provider in _providers)
            {
                provider.Hardware.Clear();
            }

            _hardware.Clear();
            _hardwareRefreshRevisions.Clear();

            InvalidateRefreshOperations();
        }

        /// <summary>
        /// Processes dispose hardware item for the hardware component.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        private static void DisposeHardwareItem(IHardware item)
        {
            if (item is IDisposable disposable)
            {
                try
                {
                    disposable.Dispose();
                }
                catch
                {
                    // A faulty hardware item must not interrupt the remaining cleanup.
                }
            }
        }

        /// <summary>
        /// Processes dispose providers for the hardware component.
        /// </summary>
        private void DisposeProviders()
        {
            // Detach and dispose every provider independently so one cleanup failure cannot stop the rest.
            foreach (var provider in _providers)
            {
                provider.RediscoveryRequested -= OnProviderRediscoveryRequested;

                try
                {
                    provider.Dispose();
                }
                catch
                {
                    // A faulty provider must not interrupt the remaining cleanup.
                }
            }

            _providers.Clear();

            InvalidateRefreshOperations();
        }

        /// <summary>
        /// Executes fan control write.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="manualDutyPercent">The manual duty, or <see langword="null"/> for automatic mode.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardware"/> is <see langword="null"/>.
        /// </exception>
        private bool ExecuteFanControlWrite(
            IHardware hardware,
            IFanControl control,
            int? manualDutyPercent)
        {
            // Resolve the live controller and serialize the write so stale UI commands cannot target a replaced hardware instance.
            if (hardware == null)
            {
                throw new ArgumentNullException(nameof(hardware));
            }

            ThrowIfDisposed();

            _refreshSemaphore.Wait();

            try
            {
                ThrowIfDisposed();

                return ApplyFanControlWrite(hardware, control, manualDutyPercent);
            }
            finally
            {
                _refreshSemaphore.Release();
            }
        }

        /// <summary>
        /// Executes fan control write async.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="manualDutyPercent">The manual duty, or <see langword="null"/> for automatic mode.</param>
        /// <param name="cancellationToken">A token that signals when the operation should be canceled.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardware"/> is <see langword="null"/>.
        /// </exception>
        private async Task<bool> ExecuteFanControlWriteAsync(
            IHardware hardware,
            IFanControl control,
            int? manualDutyPercent,
            CancellationToken cancellationToken)
        {
            // Serialize writes with refresh/discovery and refresh the affected hardware immediately after success.
            if (hardware == null)
            {
                throw new ArgumentNullException(nameof(hardware));
            }

            ThrowIfDisposed();
            await _refreshSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                ThrowIfDisposed();

                return await Task.Run(
                    () => ApplyFanControlWrite(hardware, control, manualDutyPercent),
                    cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _refreshSemaphore.Release();
            }
        }

        /// <summary>
        /// Resolves the live control, applies the requested setting and refreshes the hardware on success.
        /// </summary>
        /// <param name="hardware">The hardware whose current instance is resolved.</param>
        /// <param name="control">The control whose current instance is resolved.</param>
        /// <param name="manualDutyPercent">The manual duty, or <see langword="null"/> for automatic mode.</param>
        /// <returns><see langword="true"/> if the live control accepted the write.</returns>
        private bool ApplyFanControlWrite(IHardware hardware, IFanControl control, int? manualDutyPercent)
        {
            var liveHardware = ResolveLiveHardware(hardware);

            if (liveHardware is not IFanControlController controller)
            {
                return false;
            }

            var liveControl = ResolveLiveFanControl(liveHardware, control);

            if (liveControl == null)
            {
                return false;
            }

            var success = manualDutyPercent.HasValue
                ? liveControl.CanSetManualDuty && controller.TrySetManualFanDutyPercent(liveControl, manualDutyPercent.Value)
                : liveControl.CanSetAutomaticMode && controller.TrySetAutomaticFanControl(liveControl);

            if (success)
            {
                RefreshAfterFanControlWrite(liveHardware);
            }

            return success;
        }

        /// <summary>
        /// Initializes providers.
        /// </summary>
        private void InitializeProviders()
        {
            var totalStopwatch = Stopwatch.StartNew();

            _providerDiagnostics.Clear();

            try
            {
                // Open the privileged driver once before constructing any provider whose factory may require it.
                var needsDriver = _registrations.Any(registration =>
                    registration.RequiresDriver
                 || registration.DriverProviderFactory != null);

                if (needsDriver)
                {
                    TryOpenDriver();
                }

                // Keep diagnostics aligned with registration order even though provider initialization may run concurrently.
                var diagnostics     = new HardwareProviderDiagnostic[_registrations.Count];
                var providerStates  = new HardwareProviderState[_registrations.Count];
                var providerIndexes = new List<int>();

                _timingDiagnostics.LastProviderInitializationProviderCount = _registrations.Count;

                // Initialize every provider registration while preserving its diagnostic and result index.
                for (int i = 0; i < _registrations.Count; ++i)
                {
                    var registration = _registrations[i];

                    var diagnostic = new HardwareProviderDiagnostic(registration.Name, registration.RequiresDriver);

                    diagnostics[i] = diagnostic;

                    _providerDiagnostics.Add(diagnostic);

                    if (registration.RequiresDriver && _driver == null)
                    {
                        diagnostic.MarkSkipped(
                            string.IsNullOrWhiteSpace(DriverError)
                                ? "The driver is unavailable."
                                : DriverError);

                        var logger = GetLogger(registration.AssemblyName);

                        if (CanLog(logger, LogLevel.Warn))
                        {
                            logger.Log(LogLevel.Warn, registration.Name, "Provider initialization was skipped because the driver is unavailable.");
                        }

                        continue;
                    }

                    providerIndexes.Add(i);
                }

                var maximumParallelism = GetMaximumProviderInitializationParallelism(providerIndexes.Count);

                _timingDiagnostics.LastProviderInitializationParallelism = maximumParallelism;

                if (maximumParallelism <= 1)
                {
                    foreach (var index in providerIndexes)
                    {
                        providerStates[index] = InitializeProvider(_registrations[index], diagnostics[index]);
                    }
                }
                else
                {
                    Parallel.ForEach(
                        providerIndexes,
                        new ParallelOptions { MaxDegreeOfParallelism = maximumParallelism },
                        index =>
                            providerStates[index] = InitializeProvider(_registrations[index], diagnostics[index]));
                }

                foreach (var providerState in providerStates)
                {
                    if (providerState != null)
                    {
                        AddProvider(providerState);
                    }
                }
            }
            finally
            {
                totalStopwatch.Stop();

                _timingDiagnostics.LastProviderInitializationDurationMilliseconds =
                    TimeSpanExtensions.ToDurationMilliseconds(totalStopwatch.Elapsed);
            }
        }

        /// <summary>
        /// Applies provider hardware.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="discoveredHardware">The discovered hardware used by the operation.</param>
        /// <param name="changes">The changes used by the operation.</param>
        private void ApplyProviderHardware(
            HardwareProviderState provider,
            Dictionary<string, IHardware> discoveredHardware,
            ICollection<HardwareChangedEventArgs<IHardware>> changes)
        {
            var existingHardware = provider.Hardware.ToArray();

            // Reuse hardware objects by ID and dispose only entries that disappeared from the provider snapshot.
            foreach (var existing in existingHardware)
            {
                var hardwareID = existing.ID ?? string.Empty;

                if (discoveredHardware.TryGetValue(hardwareID, out var discovered))
                {
                    discoveredHardware.Remove(hardwareID);

                    if (ReferenceEquals(existing, discovered))
                    {
                        continue;
                    }

                    if (HardwareRefreshStatusUtilities.ShouldReplace(existing))
                    {
                        ReplaceProviderHardware(provider, existing, discovered);
                    }
                    else
                    {
                        DisposeHardwareItem(discovered);
                    }

                    continue;
                }

                RemoveProviderHardware(provider, existing, changes);

                var removalLogger = GetLogger(existing.GetType().Assembly.GetName().Name);

                if (CanLog(removalLogger, LogLevel.Info))
                {
                    removalLogger.Log(LogLevel.Info, provider.Name, $"Hardware removed: ID='{hardwareID}', type={existing.HardwareType}.");
                }
            }

            // Add every genuinely new discovery result and dispose duplicates that became established concurrently.
            foreach (var discovered in discoveredHardware.Values)
            {
                if (_hardware.Any(item => StringComparer.OrdinalIgnoreCase.Equals(item.ID, discovered.ID)))
                {
                    DisposeHardwareItem(discovered);
                    continue;
                }

                provider.Hardware.Add(discovered);
                _hardware.Add(discovered);

                InvalidateRefreshOperations();

                changes.Add(new HardwareChangedEventArgs<IHardware>(discovered, HardwareChangeType.Added));

                var additionLogger = GetLogger(discovered.GetType().Assembly.GetName().Name);

                if (CanLog(additionLogger, LogLevel.Info))
                {
                    additionLogger.Log(LogLevel.Info, provider.Name,
                        $"Hardware discovered: ID='{discovered.ID}', type={discovered.HardwareType}, sensors={discovered.Sensors.Count}.");
                }
            }
        }

        /// <summary>
        /// Retrieves maximum discovery parallelism.
        /// </summary>
        /// <param name="providerCount">The provider count used by the operation.</param>
        /// <returns>The requested maximum discovery parallelism.</returns>
        private static int GetMaximumDiscoveryParallelism(int providerCount)
        {
            if (providerCount < MinimumParallelDiscoveryProviderCount)
            {
                return 1;
            }

            var processorParallelism = Math.Max(MinimumParallelDiscoveryProviderCount, Environment.ProcessorCount);
            var cappedParallelism    = Math.Min(s_maximumParallelDiscoveryProviderCount, processorParallelism);

            return Math.Min(providerCount, cappedParallelism);
        }

        /// <summary>
        /// Retrieves maximum provider initialization parallelism.
        /// </summary>
        /// <param name="providerCount">The provider count used by the operation.</param>
        /// <returns>The requested maximum provider initialization parallelism.</returns>
        private static int GetMaximumProviderInitializationParallelism(int providerCount)
        {
            if (providerCount < MinimumParallelProviderInitializationCount)
            {
                return 1;
            }

            var processorParallelism = Math.Max(MinimumParallelProviderInitializationCount, Environment.ProcessorCount);
            var cappedParallelism    = Math.Min(s_maximumParallelProviderInitializationCount, processorParallelism);

            return Math.Min(providerCount, cappedParallelism);
        }

        /// <summary>
        /// Retrieves providers to discover.
        /// </summary>
        /// <param name="providers">The providers used by the operation.</param>
        /// <param name="force">The force used by the operation.</param>
        /// <param name="periodicOnly">The periodic only used by the operation.</param>
        /// <returns>The requested providers to discover entries.</returns>
        private List<HardwareProviderState> GetProvidersToDiscover(
            IEnumerable<HardwareProviderState> providers,
            bool force,
            bool periodicOnly)
        {
            var result = new List<HardwareProviderState>();

            var defaultInterval = periodicOnly ? RediscoveryInterval : TimeSpan.Zero;
            var now = periodicOnly ? Stopwatch.GetTimestamp() : 0;

            // Filter every provider by rediscovery mode and its own scheduling state.
            foreach (var provider in providers)
            {
                if (periodicOnly
                 && (provider.Provider is not IPeriodicHardwareRediscoveryProvider
                  || GetPeriodicRediscoveryDelay(provider, defaultInterval, now) != TimeSpan.Zero))
                {
                    continue;
                }

                if (provider.ShouldDiscover(force))
                {
                    result.Add(provider);
                }
            }

            return result;
        }

        /// <summary>
        /// Discovers provider.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="rediscovery">The rediscovery used by the operation.</param>
        /// <param name="startedAt">The discovery pass start in monotonic stopwatch ticks.</param>
        /// <returns>The value produced by discover provider.</returns>
        private HardwareProviderDiscoveryResult DiscoverProvider(HardwareProviderState provider, bool rediscovery, long startedAt)
        {
            provider.RecordDiscoveryStart(startedAt);

            var stopwatch = Stopwatch.StartNew();

            try
            {
                var discoveredHardware = DiscoverProviderHardware(provider, rediscovery);

                stopwatch.Stop();

                var logger = GetLogger(provider.Provider.GetType().Assembly.GetName().Name);

                if (CanLog(logger, LogLevel.Debug))
                {
                    logger.Log(LogLevel.Debug, provider.Name,
                        $"Discovery completed: count={discoveredHardware.Count}, rediscovery={rediscovery}, duration={stopwatch.ElapsedMilliseconds} ms.");
                }

                return HardwareProviderDiscoveryResult.Successful(provider, discoveredHardware, stopwatch.Elapsed);
            }
            catch (Exception ex)
            {
                // Isolate a failed provider so storage, network or optional hardware probing cannot abort discovery
                // for the rest of the monitor.
                stopwatch.Stop();

                GetLogger(provider.Provider.GetType().Assembly.GetName().Name)?
                    .Log(LogLevel.Error, provider.Name, "Hardware discovery failed.", ex);

                return HardwareProviderDiscoveryResult.Failed(provider, ex, stopwatch.Elapsed);
            }
        }

        /// <summary>
        /// Discovers providers.
        /// </summary>
        /// <param name="providers">The providers used by the operation.</param>
        /// <param name="rediscovery">The rediscovery used by the operation.</param>
        /// <param name="maximumParallelism">When this method returns, contains the maximum parallelism result.</param>
        /// <returns>The discover providers entries.</returns>
        private HardwareProviderDiscoveryResult[] DiscoverProviders(
            IReadOnlyList<HardwareProviderState> providers,
            bool rediscovery,
            out int maximumParallelism)
        {
            var result = new HardwareProviderDiscoveryResult[providers.Count];

            // Providers selected together share the same scheduling baseline.
            var startedAt = Stopwatch.GetTimestamp();

            maximumParallelism = GetMaximumDiscoveryParallelism(providers.Count);

            if (maximumParallelism <= 1)
            {
                // Discover each selected provider and retain its result in the matching position.
                for (int i = 0; i < providers.Count; ++i)
                {
                    result[i] = DiscoverProvider(providers[i], rediscovery, startedAt);
                }
            }
            else
            {
                Parallel.For(
                    0,
                    providers.Count,
                    new ParallelOptions { MaxDegreeOfParallelism = maximumParallelism },
                    index => result[index] = DiscoverProvider(providers[index], rediscovery, startedAt));
            }

            return result;
        }

        /// <summary>
        /// Applies provider discovery result.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="changes">The changes used by the operation.</param>
        private void ApplyProviderDiscoveryResult(
            HardwareProviderDiscoveryResult result,
            ICollection<HardwareChangedEventArgs<IHardware>> changes)
        {
            result.Provider.Diagnostic.SetDiscoveryMeasurements(
                GetProviderPerformanceMeasurements(result.Provider.Provider));

            if (!result.Succeeded)
            {
                result.Provider.Diagnostic.MarkDiscoveryFailed(result.Exception, result.Duration);

                result.Provider.RequestDiscovery();

                return;
            }

            try
            {
                ApplyProviderHardware(result.Provider, result.DiscoveredHardware, changes);

                result.Provider.Diagnostic.MarkDiscoverySucceeded(result.Provider.Hardware.Count, result.Duration);
            }
            catch (Exception ex)
            {
                result.Provider.Diagnostic.MarkDiscoveryFailed(ex, result.Duration);

                GetLogger(result.Provider.Provider.GetType().Assembly.GetName().Name)?
                    .Log(LogLevel.Error, result.Provider.Name, "Applying discovered hardware failed.", ex);

                result.Provider.RequestDiscovery();
            }
        }

        /// <summary>
        /// Processes rediscover providers for the hardware component.
        /// </summary>
        /// <param name="force">The force used by the operation.</param>
        /// <param name="periodicOnly">The periodic only used by the operation.</param>
        /// <param name="sortHardware">The sort hardware used by the operation.</param>
        /// <param name="rediscovery">The rediscovery used by the operation.</param>
        /// <returns>The rediscover providers entries.</returns>
        private IReadOnlyList<HardwareChangedEventArgs<IHardware>> RediscoverProviders(
            bool force,
            bool periodicOnly = false,
            bool sortHardware = true,
            bool rediscovery = true)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                var providersToDiscover = GetProvidersToDiscover(_providers, force, periodicOnly);

                _timingDiagnostics.LastProviderDiscoveryProviderCount = providersToDiscover.Count;

                var discoveryResults = DiscoverProviders(providersToDiscover, rediscovery, out var maximumParallelism);

                _timingDiagnostics.LastProviderDiscoveryParallelism = maximumParallelism;

                return ApplyProviderDiscoveryResults(discoveryResults, sortHardware);
            }
            finally
            {
                stopwatch.Stop();

                _timingDiagnostics.LastProviderDiscoveryDurationMilliseconds =
                    TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed);
            }
        }

        /// <summary>
        /// Applies provider discovery results.
        /// </summary>
        /// <param name="discoveryResults">The discovery results produced by the operation.</param>
        /// <param name="sortHardware">The sort hardware used by the operation.</param>
        /// <returns>The apply provider discovery results entries.</returns>
        private IReadOnlyList<HardwareChangedEventArgs<IHardware>> ApplyProviderDiscoveryResults(
            IReadOnlyList<HardwareProviderDiscoveryResult> discoveryResults,
            bool sortHardware)
        {
            var changes = new List<HardwareChangedEventArgs<IHardware>>();

            // Merge each provider result. A provider can update its live roots in place even if discovery fails.
            foreach (var result in discoveryResults)
            {
                ApplyProviderDiscoveryResult(result, changes);
                MarkHardwareRefreshed(result.Provider.Hardware);
            }

            // Sort only after every provider result has been merged; sorting between results would repeatedly move
            // hardware and make change-event ordering depend on task completion timing.
            if (sortHardware && discoveryResults.Count > 0)
            {
                _hardware.Sort(CompareHardware);
            }

            return changes;
        }

        /// <summary>
        /// Processes raise hardware changed for the hardware component.
        /// </summary>
        /// <param name="changes">The changes used by the operation.</param>
        private void RaiseHardwareChanged(IReadOnlyList<HardwareChangedEventArgs<IHardware>> changes)
        {
            var handlers = HardwareChanged;

            foreach (var change in changes)
            {
                handlers.InvokeAllSafely(this, change);

                // Keep removed hardware alive while subscribers inspect the event, then release its native resources.
                if (change.ChangeType == HardwareChangeType.Removed)
                {
                    DisposeHardwareItem(change.Hardware);
                }
            }
        }

        /// <summary>
        /// Determines whether cel pending explicit rediscovery requests.
        /// </summary>
        private void CancelPendingExplicitRediscoveryRequests()
        {
            lock (_rediscoveryRequestSyncRoot)
            {
                while (_explicitRediscoveryRequests.Count > 0)
                {
                    _explicitRediscoveryRequests.Dequeue().TrySetCanceled();
                }
            }
        }

        /// <summary>
        /// Processes complete explicit rediscovery requests for the hardware component.
        /// </summary>
        /// <param name="requests">The requests used by the operation.</param>
        /// <param name="exception">The exception that describes the reported failure.</param>
        private static void CompleteExplicitRediscoveryRequests(
            IEnumerable<TaskCompletionSource<bool>> requests,
            Exception exception)
        {
            // Complete every coalesced request with the shared rediscovery result or failure.
            foreach (var request in requests)
            {
                if (exception == null)
                {
                    request.TrySetResult(true);
                }
                else
                {
                    request.TrySetException(exception);
                }
            }
        }

        /// <summary>
        /// Processes dequeue explicit rediscovery requests for the hardware component.
        /// </summary>
        /// <returns>The dequeue explicit rediscovery requests entries.</returns>
        private List<TaskCompletionSource<bool>> DequeueExplicitRediscoveryRequests()
        {
            var result = new List<TaskCompletionSource<bool>>();

            lock (_rediscoveryRequestSyncRoot)
            {
                while (_explicitRediscoveryRequests.Count > 0)
                {
                    var request = _explicitRediscoveryRequests.Dequeue();

                    if (!request.Task.IsCompleted)
                    {
                        result.Add(request);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Processes dispose removed hardware for the hardware component.
        /// </summary>
        /// <param name="changes">The changes used by the operation.</param>
        private static void DisposeRemovedHardware(IEnumerable<HardwareChangedEventArgs<IHardware>> changes)
        {
            foreach (var change in changes)
            {
                if (change.ChangeType == HardwareChangeType.Removed)
                {
                    DisposeHardwareItem(change.Hardware);
                }
            }
        }

        /// <summary>
        /// Handles provider rediscovery requested notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        private void OnProviderRediscoveryRequested(object sender, EventArgs e)
        {
            RequestBackgroundRediscovery();
        }

        /// <summary>
        /// Processes request background rediscovery for the hardware component.
        /// </summary>
        private void RequestBackgroundRediscovery()
        {
            if (_disposed)
            {
                return;
            }

            Interlocked.Exchange(ref _requestedRediscoveryPending, 1);

            SignalRediscoveryWorker();
        }

        /// <summary>
        /// Waits for rediscovery requests and for periodic providers to become due.
        /// </summary>
        private void ProcessRediscoveryRequests()
        {
            try
            {
                // Recalculate the deadline after every request, schedule change, or periodic pass.
                while (!_disposed)
                {
                    _rediscoveryWorkerSignal.WaitOne(GetRediscoveryWaitMilliseconds());

                    if (_disposed)
                    {
                        break;
                    }

                    // Requests can arrive at the same time as a periodic deadline.
                    ProcessRediscoveryWork(GetRediscoveryWaitMilliseconds() == 0);
                }
            }
            finally
            {
                CancelPendingExplicitRediscoveryRequests();
            }
        }

        /// <summary>
        /// Processes queued rediscovery requests and any due periodic work.
        /// </summary>
        /// <param name="periodicRequested">Whether a periodic provider is due.</param>
        private void ProcessRediscoveryWork(bool periodicRequested)
        {
            // Merge explicit callers with periodic and externally requested work into one discovery
            // pass, while retaining explicit completion sources for individual error reporting.
            var explicitRequests     = DequeueExplicitRediscoveryRequests();
            var rediscoveryRequested = Interlocked.Exchange(ref _requestedRediscoveryPending, 0) != 0;

            if (explicitRequests.Count > 0)
            {
                Exception explicitRediscoveryException = null;

                try
                {
                    RediscoverProvidersInBackground(force: true, periodicOnly: false);
                }
                catch (Exception ex)
                {
                    explicitRediscoveryException = ex;
                }

                CompleteExplicitRediscoveryRequests(explicitRequests, explicitRediscoveryException);
            }
            else if (periodicRequested)
            {
                TryRediscoverProvidersInBackground(force: true, periodicOnly: true);
            }

            if (rediscoveryRequested)
            {
                TryRediscoverProvidersInBackground(force: false, periodicOnly: false);
            }
        }

        /// <summary>
        /// Processes rediscover providers in background for the hardware component.
        /// </summary>
        /// <param name="force">The force used by the operation.</param>
        /// <param name="periodicOnly">The periodic only used by the operation.</param>
        private void RediscoverProvidersInBackground(bool force, bool periodicOnly)
        {
            // Run provider discovery off the polling path, then merge results under the monitor synchronization context.
            var stopwatch = Stopwatch.StartNew();

            IReadOnlyList<HardwareChangedEventArgs<IHardware>> changes = Array.Empty<HardwareChangedEventArgs<IHardware>>();

            try
            {
                var providersToDiscover = GetProvidersToDiscover(_providers, force, periodicOnly);

                _timingDiagnostics.LastProviderDiscoveryProviderCount = providersToDiscover.Count;

                if (providersToDiscover.Count == 0)
                {
                    _timingDiagnostics.LastProviderDiscoveryParallelism = 0;

                    return;
                }

                var discoveryResults = DiscoverProviders(providersToDiscover, true, out var maximumParallelism);

                _timingDiagnostics.LastProviderDiscoveryParallelism = maximumParallelism;

                _refreshSemaphore.Wait();

                try
                {
                    changes = ApplyProviderDiscoveryResults(discoveryResults, true);
                }
                finally
                {
                    _refreshSemaphore.Release();
                }
            }
            finally
            {
                stopwatch.Stop();

                _timingDiagnostics.LastProviderDiscoveryDurationMilliseconds =
                    TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed);
            }

            if (_disposed)
            {
                DisposeRemovedHardware(changes);
            }
            else
            {
                RaiseHardwareChanged(changes);
            }
        }

        /// <summary>
        /// Processes signal rediscovery worker for the hardware component.
        /// </summary>
        private void SignalRediscoveryWorker()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                _rediscoveryWorkerSignal.Set();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        /// <summary>
        /// Stops rediscovery worker.
        /// </summary>
        private void StopRediscoveryWorker()
        {
            try
            {
                _rediscoveryWorkerSignal.Set();
            }
            catch (ObjectDisposedException)
            {
            }

            var thread = _rediscoveryThread;

            if (thread != null && thread != Thread.CurrentThread)
            {
                thread.Join();
            }

            _rediscoveryThread = null;

            CancelPendingExplicitRediscoveryRequests();
        }

        /// <summary>
        /// Attempts to rediscover providers in background.
        /// </summary>
        /// <param name="force">The force used by the operation.</param>
        /// <param name="periodicOnly">The periodic only used by the operation.</param>
        private void TryRediscoverProvidersInBackground(bool force, bool periodicOnly)
        {
            try
            {
                RediscoverProvidersInBackground(force, periodicOnly);
            }
            catch (Exception ex)
            {
                // A later provider signal or periodic deadline can retry the failed discovery.
                GetLogger(typeof(HardwareMonitor).Assembly.GetName().Name)?
                    .Log(LogLevel.Error, nameof(HardwareMonitor), "Background hardware rediscovery failed.", ex);
            }
        }

        /// <summary>
        /// Starts rediscovery worker.
        /// </summary>
        private void StartRediscoveryWorker()
        {
            if (_disposed || _rediscoveryThread != null)
            {
                return;
            }

            _rediscoveryThread = new Thread(ProcessRediscoveryRequests)
            {
                IsBackground = true,
                Name         = $"{nameof(HardwareMonitor)} Rediscovery",
            };

            _rediscoveryThread.Start();
        }

        /// <summary>
        /// Gets the worker wait time for the next periodic discovery.
        /// </summary>
        /// <returns>The delay in milliseconds, or <see cref="Timeout.Infinite"/> when no provider is scheduled.</returns>
        private int GetRediscoveryWaitMilliseconds()
        {
            var interval = RediscoveryInterval;
            var next     = TimeSpan.MaxValue;
            var now      = Stopwatch.GetTimestamp();

            // Find the earliest rediscovery deadline across the periodic providers.
            foreach (var provider in _periodicRediscoveryProviders)
            {
                var delay = GetPeriodicRediscoveryDelay(provider, interval, now);

                if (delay < next)
                {
                    next = delay;
                }
            }

            // Round up fractional milliseconds and stay within the wait handle's range.
            return next == TimeSpan.MaxValue
                 ? Timeout.Infinite
                 : (int)Math.Min(int.MaxValue, Math.Ceiling(next.TotalMilliseconds));
        }

        /// <summary>
        /// Calculates the remaining time until a periodic provider is due.
        /// </summary>
        /// <param name="provider">The provider whose last attempt determines the deadline.</param>
        /// <param name="defaultInterval">The interval inherited by providers.</param>
        /// <param name="now">The current monotonic timestamp in stopwatch ticks.</param>
        /// <returns>The remaining delay, or <see cref="TimeSpan.MaxValue"/> if periodic discovery is disabled.</returns>
        private TimeSpan GetPeriodicRediscoveryDelay(HardwareProviderState provider, TimeSpan defaultInterval, long now)
        {
            var interval = _providerRediscoveryIntervals.TryGetValue(provider.Name, out var configured)
                ? configured
                : defaultInterval;

            if (interval == TimeSpan.Zero)
            {
                return TimeSpan.MaxValue;
            }

            var lastStart = provider.LastDiscoveryStartTimestamp;

            if (lastStart == 0)
            {
                return interval;
            }

            var elapsed = TimeSpan.FromSeconds(Math.Max(0, now - lastStart) / (double)Stopwatch.Frequency);

            return elapsed >= interval ? TimeSpan.Zero : interval - elapsed;
        }

        /// <summary>
        /// Resolves the current hardware instance owned by this monitor.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>The current hardware instance, or <see langword="null"/> when it is no longer available.</returns>
        private IHardware ResolveLiveHardware(IHardware hardware)
        {
            return _hardware.FirstOrDefault(item => ReferenceEquals(item, hardware))
                ?? _hardware.FirstOrDefault(item =>
                    !string.IsNullOrWhiteSpace(hardware.ID)
                 && string.Equals(item.ID, hardware.ID, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Resolves the current fan-control instance owned by the supplied hardware.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>The current fan-control instance, or <see langword="null"/> when it is no longer available.</returns>
        private static IFanControl ResolveLiveFanControl(IHardware hardware, IFanControl control)
        {
            if (hardware == null || control == null)
            {
                return null;
            }

            var controls = hardware.Controls?.OfType<IFanControl>() ?? Enumerable.Empty<IFanControl>();

            return controls.FirstOrDefault(item => ReferenceEquals(item, control))
                ?? controls.FirstOrDefault(item =>
                    !string.IsNullOrWhiteSpace(control.ID)
                 && string.Equals(item.ID, control.ID, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Refreshes after fan control write.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        private static void RefreshAfterFanControlWrite(IHardware hardware)
        {
            try
            {
                if (hardware is IFanControlRefreshableHardware refreshableHardware)
                {
                    refreshableHardware.RefreshFanControls();
                }
                else
                {
                    hardware.Refresh();
                }
            }
            catch
            {
                // The write succeeded even if the immediate readback fails.
            }
        }

        /// <summary>
        /// Retrieves maximum refresh parallelism.
        /// </summary>
        /// <param name="hardwareCount">The hardware count used by the operation.</param>
        /// <returns>The requested maximum refresh parallelism.</returns>
        private static int GetMaximumRefreshParallelism(int hardwareCount)
        {
            if (hardwareCount < MinimumParallelRefreshHardwareCount)
            {
                return 1;
            }

            var processorParallelism = Math.Max(MinimumParallelRefreshHardwareCount, Environment.ProcessorCount);
            var cappedParallelism    = Math.Min(s_maximumParallelRefreshHardwareCount, processorParallelism);

            return Math.Min(hardwareCount, cappedParallelism);
        }

        /// <summary>
        /// Runs the selected refresh operations and records a revision for each affected hardware root.
        /// </summary>
        /// <param name="hardwareTypes">The categories to refresh, or <see langword="null"/> for all categories.</param>
        /// <returns>The refresh hardware entries.</returns>
        private IReadOnlyList<HardwareChangedEventArgs<IHardware>> RefreshHardware(ISet<HardwareType> hardwareTypes)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                var refreshOperations  = GetRefreshOperations()
                    .Where(refreshOperation => refreshOperation.AppliesTo(hardwareTypes))
                    .ToArray();

                var maximumParallelism = GetMaximumRefreshParallelism(refreshOperations.Length);

                Volatile.Write(ref _lastRefreshParallelism, maximumParallelism);

                var logger = GetLogger(typeof(HardwareMonitor).Assembly.GetName().Name);

                if (CanLog(logger, LogLevel.Trace))
                {
                    var categories = hardwareTypes == null
                        ? "all"
                        : string.Join(",", hardwareTypes.OrderBy(type => type));

                    logger.Log(LogLevel.Trace, nameof(HardwareMonitor),
                        $"Refresh cycle scheduled: categories={categories}, operations={refreshOperations.Length}, maximumParallelism={maximumParallelism}.");
                }

                // Small refresh sets stay synchronous; larger sets use the configured cap to avoid saturating I/O.
                if (maximumParallelism <= 1)
                {
                    // Run each selected refresh operation on the current thread.
                    foreach (var refreshOperation in refreshOperations)
                    {
                        ExecuteRefreshOperation(refreshOperation);
                    }
                }
                else
                {
                    Parallel.ForEach(
                        refreshOperations,
                        new ParallelOptions { MaxDegreeOfParallelism = maximumParallelism },
                        ExecuteRefreshOperation);
                }

                // Record all roots belonging to each selected operation.
                foreach (var refreshOperation in refreshOperations)
                {
                    MarkHardwareRefreshed(refreshOperation.Hardware);
                }
            }
            finally
            {
                stopwatch.Stop();

                Interlocked.Exchange(
                    ref _lastRefreshDurationMilliseconds,
                    TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed));
            }

            // Providers request discovery during refresh when a hot-plug or topology change is observed.
            if (_providers.Any(provider => provider.IsDiscoveryRequested))
            {
                RequestBackgroundRediscovery();
            }

            return Array.Empty<HardwareChangedEventArgs<IHardware>>();
        }

        /// <summary>
        /// Retrieves refresh operations.
        /// </summary>
        /// <returns>The requested refresh operations entries.</returns>
        private IReadOnlyList<HardwareRefreshOperation> GetRefreshOperations()
        {
            if (_refreshOperations != null)
            {
                return _refreshOperations;
            }

            var refreshOperations = new List<HardwareRefreshOperation>();

            // Build one cached refresh operation per batch provider or individual hardware item.
            foreach (var provider in _providers)
            {
                var providerHardware = provider.Hardware.ToArray();

                if (providerHardware.Length == 0)
                {
                    continue;
                }

                if (provider.Provider is IHardwareBatchRefreshProvider batchRefreshProvider)
                {
                    // Batch providers coordinate a shared transport once for all of their hardware and must remain a
                    // single parallel work item.
                    refreshOperations.Add(new HardwareRefreshOperation(providerHardware, batchRefreshProvider));
                    continue;
                }

                // Cache one refresh operation for each root of an individual-refresh provider.
                foreach (var item in providerHardware)
                {
                    refreshOperations.Add(new HardwareRefreshOperation(new[] { item }));
                }
            }

            _refreshOperations = refreshOperations;

            return _refreshOperations;
        }

        /// <summary>
        /// Refreshes a provider's hardware in one batch or refreshes a single root.
        /// </summary>
        /// <param name="operation">The selected refresh work item.</param>
        private void ExecuteRefreshOperation(HardwareRefreshOperation operation)
        {
            if (operation.BatchProvider != null)
            {
                RefreshHardwareBatch(operation.BatchProvider, operation.Hardware);
            }
            else
            {
                RefreshHardwareItem(operation.Hardware[0]);
            }
        }

        /// <summary>
        /// Assigns a new refresh revision to the supplied hardware roots.
        /// </summary>
        /// <param name="hardware">The roots participating in a refresh operation or discovery result.</param>
        private void MarkHardwareRefreshed(IReadOnlyList<IHardware> hardware)
        {
            if (hardware.Count == 0)
            {
                return;
            }

            var revision = ++_hardwareRefreshRevision;

            // Record the same revision for each root affected by the operation.
            foreach (var item in hardware)
            {
                _hardwareRefreshRevisions[item] = revision;
            }
        }

        /// <summary>
        /// Processes invalidate refresh operations for the hardware component.
        /// </summary>
        private void InvalidateRefreshOperations()
        {
            _refreshOperations = null;
        }

        /// <summary>
        /// Refreshes hardware batch.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="hardware">The hardware used by the operation.</param>
        private void RefreshHardwareBatch(IHardwareBatchRefreshProvider provider, IReadOnlyList<IHardware> hardware)
        {
            var logger    = GetLogger(provider.GetType().Assembly.GetName().Name);
            var stopwatch = Stopwatch.StartNew();

            bool refreshSucceeded = true;

            try
            {
                provider.RefreshHardware(hardware);

                if (CanLog(logger, LogLevel.Trace))
                {
                    logger.Log(LogLevel.Trace, provider.GetType().Name,
                        $"Batch refresh completed for {hardware.Count} hardware item(s) in {stopwatch.ElapsedMilliseconds} ms.");
                }
            }
            catch (Exception ex)
            {
                // A failed sensor refresh does not indicate that hardware was removed.
                refreshSucceeded = false;

                logger?.Log(LogLevel.Warn, provider.GetType().Name, "Batch sensor refresh failed; previous values are retained.", ex);
            }

            // Refresh fan-control readback for every item after the provider's shared sensor transaction.
            foreach (var item in hardware)
            {
                try
                {
                    if (item is IFanControlRefreshableHardware refreshableHardware)
                    {
                        refreshableHardware.RefreshFanControls();
                    }
                }
                catch (Exception ex)
                {
                    // Preserve the previous fan-control readback when refresh fails.
                    GetLogger(item.GetType().Assembly.GetName().Name)?
                        .Log(LogLevel.Warn, item.GetType().Name, "Fan-control readback failed; previous values are retained.", ex);
                }

                LogHardwareRefreshState(item, refreshSucceeded);
            }
        }

        /// <summary>
        /// Refreshes hardware item.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        private void RefreshHardwareItem(IHardware item)
        {
            var logger    = GetLogger(item.GetType().Assembly.GetName().Name);
            var stopwatch = Stopwatch.StartNew();

            bool refreshSucceeded = true;

            try
            {
                item.Refresh();

                if (CanLog(logger, LogLevel.Trace))
                {
                    logger.Log(LogLevel.Trace, item.GetType().Name,
                        $"Sensor refresh completed: ID='{item.ID}', duration={stopwatch.ElapsedMilliseconds} ms.");
                }
            }
            catch (Exception ex)
            {
                // Preserve the previous reading when a single hardware refresh fails.
                refreshSucceeded = false;

                logger?.Log(LogLevel.Warn, item.GetType().Name, $"Sensor refresh failed for hardware ID '{item.ID}'.", ex);
            }

            try
            {
                if (item is IFanControlRefreshableHardware refreshableHardware)
                {
                    refreshableHardware.RefreshFanControls();
                }
            }
            catch (Exception ex)
            {
                // Preserve the previous fan-control readback when refresh fails.
                logger?.Log(LogLevel.Warn, item.GetType().Name, $"Fan-control readback failed for hardware ID '{item.ID}'.", ex);
            }

            LogHardwareRefreshState(item, refreshSucceeded);
        }

        /// <summary>
        /// Records refresh status, sensor readings and fan-control readback for a hardware tree.
        /// Sensor-level entries are deliberately limited to the explicit trace setting.
        /// </summary>
        /// <param name="root">The refreshed hardware item.</param>
        /// <param name="operationSucceeded">Whether the refresh call completed successfully.</param>
        private void LogHardwareRefreshState(IHardware root, bool operationSucceeded)
        {
            var pending = new Stack<IHardware>();
            var visited = new HashSet<IHardware>(HardwareReferenceComparer.Instance);

            pending.Push(root);

            while (pending.Count > 0)
            {
                var hardware = pending.Pop();

                if (hardware == null || !visited.Add(hardware))
                {
                    continue;
                }

                var logger = GetLogger(hardware.GetType().Assembly.GetName().Name);
                var reportedSuccess = (hardware as IHardwareRefreshStatus)?.LastRefreshSucceeded;

                if (reportedSuccess == false)
                {
                    logger?.Log(LogLevel.Warn, hardware.GetType().Name,
                        $"Hardware ID '{hardware.ID}' reported an unsuccessful refresh; readings may be unavailable or stale.");
                }

                if (CanLog(logger, LogLevel.Trace))
                {
                    try
                    {
                        var sensors  = hardware.Sensors  ?? Array.Empty<ISensor >();
                        var controls = hardware.Controls ?? Array.Empty<IControl>();

                        logger.Log(LogLevel.Trace, hardware.GetType().Name,
                            $"Hardware state: ID='{hardware.ID}', type={hardware.HardwareType}, operationSucceeded={operationSucceeded}, reportedSuccess={reportedSuccess?.ToString() ?? "unknown"}, sensors={sensors.Count}, controls={controls.Count}.");

                        foreach (var sensor in sensors)
                        {
                            if (sensor == null)
                            {
                                logger.Log(LogLevel.Warn, hardware.GetType().Name, $"Hardware ID '{hardware.ID}' exposed a null sensor.");
                                continue;
                            }

                            try
                            {
                                var value = sensor.Value;

                                var valueText = value.HasValue
                                    ? value.Value.ToString("G17", CultureInfo.InvariantCulture)
                                    : "<unavailable>";

                                logger.Log(LogLevel.Trace, hardware.GetType().Name,
                                    $"Sensor: hardwareID='{hardware.ID}', ID='{sensor.ID}', name='{sensor.Name}', type={sensor.SensorType}, value={valueText}, unit='{sensor.Unit}'.");
                            }
                            catch (Exception ex)
                            {
                                logger.Log(LogLevel.Warn, hardware.GetType().Name,
                                    $"A sensor of hardware ID '{hardware.ID}' could not be captured for diagnostics.", ex);
                            }
                        }

                        foreach (var control in controls.OfType<IFanControl>())
                        {
                            try
                            {
                                var duty = control.CurrentDutyPercent;
                                var dutyText = duty.HasValue
                                    ? duty.Value.ToString("G17", CultureInfo.InvariantCulture)
                                    : "<unavailable>";

                                logger.Log(LogLevel.Trace, hardware.GetType().Name,
                                    $"Fan control: hardwareID='{hardware.ID}', ID='{control.ID}', mode={control.CurrentMode}, duty={dutyText}%.");
                            }
                            catch (Exception ex)
                            {
                                logger.Log(LogLevel.Warn, hardware.GetType().Name,
                                    $"A fan control of hardware ID '{hardware.ID}' could not be captured for diagnostics.", ex);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.Log(LogLevel.Warn, hardware.GetType().Name,
                            $"Hardware ID '{hardware.ID}' could not be captured for trace diagnostics.", ex);
                    }
                }

                try
                {
                    foreach (var child in hardware.SubHardware ?? Array.Empty<IHardware>())
                    {
                        if (child != null)
                        {
                            pending.Push(child);
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger?.Log(LogLevel.Warn, hardware.GetType().Name,
                        $"Sub-hardware of ID '{hardware.ID}' could not be captured for diagnostics.", ex);
                }
            }
        }

        /// <summary>
        /// Removes provider hardware.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="item">The item used by the operation.</param>
        /// <param name="changes">The changes used by the operation.</param>
        private void RemoveProviderHardware(
            HardwareProviderState provider,
            IHardware item,
            ICollection<HardwareChangedEventArgs<IHardware>> changes)
        {
            provider.Hardware.Remove(item);

            _hardware.Remove(item);
            _hardwareRefreshRevisions.Remove(item);

            InvalidateRefreshOperations();

            changes.Add(new HardwareChangedEventArgs<IHardware>(item, HardwareChangeType.Removed));
        }

        /// <summary>
        /// Processes replace provider hardware for the hardware component.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="existing">The existing used by the operation.</param>
        /// <param name="replacement">The replacement used by the operation.</param>
        private void ReplaceProviderHardware(HardwareProviderState provider, IHardware existing, IHardware replacement)
        {
            // Update both indexes before disposal so readers never observe the replacement in the global list but
            // the stale instance in its provider state.
            var hardwareIndex = _hardware.IndexOf(existing);
            var providerIndex = provider.Hardware.IndexOf(existing);

            if (hardwareIndex >= 0)
            {
                _hardware[hardwareIndex] = replacement;
            }
            else
            {
                _hardware.Add(replacement);
            }

            if (providerIndex >= 0)
            {
                provider.Hardware[providerIndex] = replacement;
            }
            else
            {
                provider.Hardware.Add(replacement);
            }

            DisposeHardwareItem(existing);
            _hardwareRefreshRevisions.Remove(existing);

            InvalidateRefreshOperations();
        }

        /// <summary>
        /// Processes throw if disposed for the hardware component.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// Thrown when the operation is attempted after the object has been disposed.
        /// </exception>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(HardwareMonitor));
            }
        }

        /// <summary>
        /// Attempts to open driver.
        /// </summary>
        private void TryOpenDriver()
        {
            DriverError                         = string.Empty;
            _lastDriverOpenDurationMilliseconds = null;
            _lastDriverOpenDiagnostic           = null;

            var stopwatch = Stopwatch.StartNew();

            try
            {
                if (!DriverDevice.TryOpen(out _driver, out var failure, _driverOptions))
                {
                    stopwatch.Stop();

                    _lastDriverOpenDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed);

                    DriverError = failure?.ToString() ?? "Driver initialization failed.";

                    _lastDriverOpenDiagnostic = DriverDevice.LastOpenDiagnostic;

                    HardwareLog.Error("Driver could not be initialized; driver-optional providers will continue.");
                    return;
                }

                HardwareLog.Info("Driver opened for hardware discovery.");

                stopwatch.Stop();

                _lastDriverOpenDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed);
                _lastDriverOpenDiagnostic           = DriverDevice.LastOpenDiagnostic;
            }
            catch (Exception ex)
            {
                // The monitor supports driver-optional providers, so retain the failure for diagnostics and continue
                // initialization without a native backend.
                stopwatch.Stop();

                _lastDriverOpenDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(stopwatch.Elapsed);
                DriverError                         = ex.FullExceptionString();
                _driver                             = null;
                _lastDriverOpenDiagnostic           = DriverDevice.LastOpenDiagnostic;

                var diagnostic = _lastDriverOpenDiagnostic;

                var diagnosticSummary = diagnostic?.NativeErrorCode is int nativeErrorCode
                    ? " NativeErrorCode=" + nativeErrorCode.ToString(CultureInfo.InvariantCulture)
                    : string.Empty;

                if (diagnostic?.ServiceCurrentState is uint serviceState)
                {
                    diagnosticSummary += "; ServiceCurrentState=" + serviceState.ToString(CultureInfo.InvariantCulture)
                                       + "; ServiceWin32ExitCode=" + diagnostic.ServiceWin32ExitCode?.ToString(CultureInfo.InvariantCulture);
                }
                else if (diagnostic?.ServiceStatusQueryErrorCode is int queryErrorCode)
                {
                    diagnosticSummary += "; ServiceStatusQueryErrorCode=" + queryErrorCode.ToString(CultureInfo.InvariantCulture);
                }

                HardwareLog.Error("Driver could not be opened; driver-optional providers will continue." + diagnosticSummary, ex);
            }
        }

        /// <summary>
        /// Initializes provider.
        /// </summary>
        /// <param name="registration">The registration used by the operation.</param>
        /// <param name="diagnostic">The diagnostic used by the operation.</param>
        /// <returns>The value produced by initialize provider.</returns>
        private HardwareProviderState InitializeProvider(
            HardwareMonitorProviderRegistration registration,
            HardwareProviderDiagnostic diagnostic)
        {
            var stopwatch = Stopwatch.StartNew();
            IHardwareProvider provider = null;

            try
            {
                provider = registration.CreateProvider(_driver);

                stopwatch.Stop();

                diagnostic.MarkInitialized(provider, stopwatch.Elapsed);

                var logger = GetLogger(provider.GetType().Assembly.GetName().Name);

                if (CanLog(logger, LogLevel.Info))
                {
                    logger.Log(LogLevel.Info, registration.Name,
                        $"Provider initialized: driver={_driver != null}, duration={stopwatch.ElapsedMilliseconds} ms.");
                }

                return new HardwareProviderState(registration.Name, provider, diagnostic);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                if (provider is IDisposable disposable)
                {
                    try
                    {
                        disposable.Dispose();
                    }
                    catch
                    {
                    }
                }

                diagnostic.MarkInitializationFailed(ex, stopwatch.Elapsed);

                GetLogger(registration.AssemblyName)?
                    .Log(LogLevel.Error, registration.Name, "Provider initialization failed.", ex);

                // One optional provider must not prevent the remaining providers from being used.
                return null;
            }
        }

        /// <summary>
        /// Retrieves provider performance measurements.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <returns>The requested provider performance measurements entries.</returns>
        private static IReadOnlyList<HardwarePerformanceMeasurement> GetProviderPerformanceMeasurements(IHardwareProvider provider)
        {
            if (provider is not IHardwarePerformanceDiagnosticProvider diagnosticProvider)
            {
                return Array.Empty<HardwarePerformanceMeasurement>();
            }

            try
            {
                return diagnosticProvider
                    .GetPerformanceMeasurements()?
                    .Where(measurement => measurement != null)
                    .ToArray()
                 ?? Array.Empty<HardwarePerformanceMeasurement>();
            }
            catch
            {
                // Diagnostics are optional and must never affect provider discovery.
                return Array.Empty<HardwarePerformanceMeasurement>();
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when hardware changed.
        /// </summary>
        public event EventHandler<HardwareChangedEventArgs<IHardware>> HardwareChanged;

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the hardware provider discovery result implementation used by the hardware monitoring system.
        /// </summary>
        sealed class HardwareProviderDiscoveryResult
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="HardwareProviderDiscoveryResult"/> class.
            /// </summary>
            /// <param name="provider">The provider used by the operation.</param>
            /// <param name="discoveredHardware">The discovered hardware used by the operation.</param>
            /// <param name="exception">The exception that describes the reported failure.</param>
            /// <param name="duration">The duration used by the operation.</param>
            /// <exception cref="ArgumentNullException">
            /// Thrown when <paramref name="provider"/> is <see langword="null"/>.
            /// </exception>
            private HardwareProviderDiscoveryResult(
                HardwareProviderState provider,
                Dictionary<string, IHardware> discoveredHardware,
                Exception exception,
                TimeSpan duration)
            {
                Provider = provider ?? throw new ArgumentNullException(nameof(provider));

                DiscoveredHardware = discoveredHardware;
                Exception          = exception;
                Duration           = duration;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the discovered hardware.
            /// </summary>
            public Dictionary<string, IHardware> DiscoveredHardware { get; }

            /// <summary>
            /// Gets the duration.
            /// </summary>
            public TimeSpan Duration { get; }

            /// <summary>
            /// Gets the exception.
            /// </summary>
            public Exception Exception { get; }

            /// <summary>
            /// Gets the provider.
            /// </summary>
            public HardwareProviderState Provider { get; }

            /// <summary>
            /// Gets the succeeded.
            /// </summary>
            public bool Succeeded => Exception == null;

            #endregion

            #region Public

            /// <summary>
            /// Processes failed for the hardware provider discovery result component.
            /// </summary>
            /// <param name="provider">The provider used by the operation.</param>
            /// <param name="exception">The exception that describes the reported failure.</param>
            /// <param name="duration">The duration used by the operation.</param>
            /// <returns>The value produced by failed.</returns>
            public static HardwareProviderDiscoveryResult Failed(
                HardwareProviderState provider,
                Exception exception,
                TimeSpan duration)
            {
                return new HardwareProviderDiscoveryResult(provider, null, exception, duration);
            }

            /// <summary>
            /// Processes successful for the hardware provider discovery result component.
            /// </summary>
            /// <param name="provider">The provider used by the operation.</param>
            /// <param name="discoveredHardware">The discovered hardware used by the operation.</param>
            /// <param name="duration">The duration used by the operation.</param>
            /// <returns>The value produced by successful.</returns>
            public static HardwareProviderDiscoveryResult Successful(
                HardwareProviderState provider,
                Dictionary<string, IHardware> discoveredHardware,
                TimeSpan duration)
            {
                return new HardwareProviderDiscoveryResult(provider, discoveredHardware, null, duration);
            }

            #endregion
        }

        #endregion
    }
}
