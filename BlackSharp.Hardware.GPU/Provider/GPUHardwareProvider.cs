// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.GPU.Detection;
using BlackSharp.Hardware.GPU.Hardware;
using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.GPU.Provider.GPUHardwareProvider>;

namespace BlackSharp.Hardware.GPU.Provider
{
    /// <summary>
    /// Provides GPU hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class GPUHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareChangeNotifier<GPUHardware>,
        IPeriodicHardwareRediscoveryProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardwareProvider"/> class.
        /// </summary>
        public GPUHardwareProvider()
            : this(new GPUHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public GPUHardwareProvider(GPUHardwareProviderOptions options)
            : this(GPUDeviceEnumeratorFactory.Create(options), options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public GPUHardwareProvider(DriverDevice device)
            : this(device, new GPUHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public GPUHardwareProvider(DriverDevice device, GPUHardwareProviderOptions options)
            : this(GPUDeviceEnumeratorFactory.Create(options), options,
                  new GPUSensorReaderFactory(device ?? throw new ArgumentNullException(nameof(device))))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="enumerator">The enumerator used by the operation.</param>
        public GPUHardwareProvider(IGPUDeviceEnumerator enumerator)
            : this(enumerator, new GPUHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="enumerator">The enumerator used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public GPUHardwareProvider(IGPUDeviceEnumerator enumerator, GPUHardwareProviderOptions options)
            : this(enumerator, options, new GPUSensorReaderFactory())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="enumerator">The enumerator used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="sensorReaderFactory">The sensor reader factory used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="enumerator"/> is <see langword="null"/>.
        /// </exception>
        public GPUHardwareProvider(
            IGPUDeviceEnumerator enumerator,
            GPUHardwareProviderOptions options,
            IGPUSensorReaderFactory sensorReaderFactory)
        {
            _enumerator = enumerator ?? throw new ArgumentNullException(nameof(enumerator));

            _options = (options ?? new GPUHardwareProviderOptions()).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            _sensorReaderFactory = sensorReaderFactory ?? throw new ArgumentNullException(nameof(sensorReaderFactory));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the enumerator state associated with this instance.
        /// </summary>
        private readonly IGPUDeviceEnumerator                      _enumerator;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<GPUHardware>        _hardwareChangeTracker = new();

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly GPUHardwareProviderOptions                _options;

        /// <summary>
        /// Stores the sensor reader factory state associated with this instance.
        /// </summary>
        private readonly IGPUSensorReaderFactory _sensorReaderFactory;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<GPUHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverGPUHardware();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> RediscoverHardware()
        {
            // HardwareMonitor serializes rediscovery with refresh and fan writes. Reset only sessions that reported
            // initialization/driver-loss failures, then let retained readers reacquire generation-bound handles.
            NvidiaGpuNativeMethods.ResetFailedSession();
            NvidiaManagementLibraryNativeMethods.ResetFailedSession();

            foreach (var hardware in _hardwareChangeTracker.Hardware)
            {
                hardware.PrepareForRediscovery();
            }

            return DiscoverHardware();
        }

        /// <summary>
        /// Discovers GPU hardware.
        /// </summary>
        /// <returns>The discover GPU hardware entries.</returns>
        public IReadOnlyList<GPUHardware> DiscoverGPUHardware()
        {
            var hardware = DiscoverGPUHardwareCore();
            var changes = _hardwareChangeTracker.Update(hardware);

            HardwareChangeTracker<GPUHardware>.RaiseChanges(this, HardwareChanged, changes);

            return hardware;
        }

        #endregion

        #region Private

        /// <summary>
        /// Discovers GPU hardware core.
        /// </summary>
        /// <returns>The discover GPU hardware core entries.</returns>
        private IReadOnlyList<GPUHardware> DiscoverGPUHardwareCore()
        {
            ClearPerformanceMeasurements();

            IReadOnlyList<GPUDeviceIdentity> identities;

            // GPU enumeration is optional on headless or unsupported systems, so discovery can continue with no identities.
            try
            {
                identities = MeasurePerformance(nameof(_enumerator.GetDisplayAdapters), _enumerator.GetDisplayAdapters);
            }
            catch (Exception ex)
            {
                HardwareLog.Error("GPU adapter enumeration failed.", ex);

                return Array.Empty<GPUHardware>();
            }

            HardwareLog.Debug($"GPU adapter enumeration returned {identities.Count} device(s).");

            var result = new List<GPUHardware>();

            var existingByID = _hardwareChangeTracker.Hardware.ToDictionary(
                item => item.ID,
                StringComparer.OrdinalIgnoreCase);

            int maximumAdapters = _options.MaximumAdapters <= 0
                ? int.MaxValue
                : _options.MaximumAdapters;

            // Reconcile each admitted GPU identity with the database and any reusable hardware instance.
            foreach (var identity in identities.Take(maximumAdapters))
            {
                var hardwareID = GPUHardware.CreateHardwareID(identity);

                if (existingByID.TryGetValue(hardwareID, out var existing)
                 && !HardwareRefreshStatusUtilities.ShouldReplace(existing))
                {
                    result.Add(existing);

                    continue;
                }

                var databaseMatch = GPUDeviceDatabase.Find(identity.VendorID, identity.DeviceID);

                if (databaseMatch.MatchKind == GPUDeviceDatabaseMatchKind.None
                 && !_options.IncludeUnknownDatabaseDevices)
                {
                    HardwareLog.Debug($"GPU PCI device {identity.VendorID:X4}:{identity.DeviceID:X4} was skipped because unknown database devices are disabled.");
                    continue;
                }

                try
                {
                    var sensorReader = _sensorReaderFactory.Create(identity);

                    result.Add(new GPUHardware(
                        identity,
                        databaseMatch,
                        sensorReader,
                        _options.EnableFanControlWrites,
                        _options.SensorLifecycleOptions));
                }
                catch (Exception ex)
                {
                    // Keep discovery resilient across partially initialized display devices.
                    HardwareLog.Log(LogLevel.Warn,
                        $"GPU sensor reader initialization failed for PCI device {identity.VendorID:X4}:{identity.DeviceID:X4}.", ex);
                }
            }

            return result;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<GPUHardware>> HardwareChanged;

        #endregion
    }
}
