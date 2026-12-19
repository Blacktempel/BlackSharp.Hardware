// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.Provider;
using BlackSharp.Hardware.Storage.Reporting;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Provides the storage hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class StorageHardware :
        IHardware,
        IHardwareRefreshStatus,
        IHardwareReportProvider,
        IHardwareStateProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageHardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="deviceAccess">The device access involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="device"/> is invalid.</exception>
        internal StorageHardware(
            StorageDevice device,
            IStorageDeviceAccess deviceAccess,
            StorageHardwareProviderOptions options)
        {
            // Initialize identity and monitoring state from one probe result so later refreshes cannot observe a half-constructed disk.
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            _deviceAccess = deviceAccess ?? throw new ArgumentNullException(nameof(deviceAccess));

            _options         = options?.Clone() ?? new StorageHardwareProviderOptions();
            _sensorLifecycle = new SensorLifecycleCollection(_options.SensorLifecycleOptions);

            // A hardware instance may absorb refreshed data only when the snapshot resolves to the same stable device.
            var stableKey = StorageDeviceIdentityMatcher.GetStableKey(device);

            if (string.IsNullOrWhiteSpace(stableKey))
            {
                throw new ArgumentException("The storage device must have a stable identity.", nameof(device));
            }

            _id = HardwareIDUtilities.CombineSegments(HardwareIDSegments.Storage, HardwareIDUtilities.SanitizePathSegment(stableKey));

            _name         = StringExtensions.FirstNotNullOrWhiteSpace(device.DisplayName, device.ProductName, device.DeviceDescription);
            _manufacturer = StringExtensions.FirstNotNullOrWhiteSpace(device.VendorName, device.Controller?.VendorName);
            _model        = StringExtensions.FirstNotNullOrWhiteSpace(device.ProductName, device.DeviceDescription, _name);

            _serialNumber = device.SerialNumber ?? string.Empty;

            _information            = StorageHardwareInformationFactory.Create(_id, device);
            _informationCultureName = HardwareLocalization.CurrentCulture.Name;

            _temperature = CreateSensor("Temperature", SensorNameKey.Temperature     , SensorType.Temperature, HardwareUnits.Celsius       );
            _health      = CreateSensor("Health"     , SensorNameKey.RemainingLife   , SensorType.Level      , HardwareUnits.Percent       );
            _freeSpace   = CreateSensor("FreeSpace"  , SensorNameKey.FreeSpace       , SensorType.Capacity   , HardwareUnits.Bytes         );
            _usedSpace   = CreateSensor("UsedSpace"  , SensorNameKey.UsedSpace       , SensorType.Load       , HardwareUnits.Percent       );
            _hostReads   = CreateSensor("HostReads"  , SensorNameKey.TotalHostReads  , SensorType.Data       , HardwareUnits.Bytes         );
            _hostWrites  = CreateSensor("HostWrites" , SensorNameKey.TotalHostWrites , SensorType.Data       , HardwareUnits.Bytes         );
            _readRate    = CreateSensor("ReadRate"   , SensorNameKey.StorageReadRate , SensorType.Throughput , HardwareUnits.BytesPerSecond);
            _writeRate   = CreateSensor("WriteRate"  , SensorNameKey.StorageWriteRate, SensorType.Throughput , HardwareUnits.BytesPerSecond);

            var transferCounterReader = _deviceAccess.CreateTransferCounterReader();

            if (transferCounterReader != null)
            {
                _transferRateSampler = new StorageTransferRateSampler(transferCounterReader);
            }

            _sensorCandidates = new ISensor[]
            {
                _temperature,
                _health,
                _freeSpace,
                _usedSpace,
                _hostReads,
                _hostWrites,
                _readRate,
                _writeRate,
            };

            ApplySnapshot(device, true);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device access state associated with this instance.
        /// </summary>
        private readonly IStorageDeviceAccess                _deviceAccess;

        /// <summary>
        /// Stores the free space state associated with this instance.
        /// </summary>
        private readonly StorageSensor                       _freeSpace;

        /// <summary>
        /// Stores the health state associated with this instance.
        /// </summary>
        private readonly StorageSensor                       _health;

        /// <summary>
        /// Stores the host reads state associated with this instance.
        /// </summary>
        private readonly StorageSensor                       _hostReads;

        /// <summary>
        /// Stores the host writes state associated with this instance.
        /// </summary>
        private readonly StorageSensor                       _hostWrites;
        private readonly string                              _id;

        /// <summary>
        /// Stores the manufacturer state associated with this instance.
        /// </summary>
        private readonly string                              _manufacturer;

        /// <summary>
        /// Stores the model state associated with this instance.
        /// </summary>
        private readonly string                              _model;

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private readonly string                              _name;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly StorageHardwareProviderOptions      _options;

        /// <summary>
        /// Holds the read throughput sensor in bytes per second.
        /// </summary>
        private readonly StorageSensor                       _readRate;

        /// <summary>
        /// Stores the sensor lifecycle state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection           _sensorLifecycle;

        /// <summary>
        /// Stores the known sensor candidates entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<ISensor>              _sensorCandidates;

        /// <summary>
        /// Stores the serial number state associated with this instance.
        /// </summary>
        private readonly string                              _serialNumber;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                              _syncRoot = new();

        /// <summary>
        /// Stores the temperature state associated with this instance.
        /// </summary>
        private readonly StorageSensor                       _temperature;

        /// <summary>
        /// Tracks the disk's operating-system I/O counters when available.
        /// </summary>
        private readonly StorageTransferRateSampler          _transferRateSampler;

        /// <summary>
        /// Holds the sensor for used partition capacity as a percentage.
        /// </summary>
        private readonly StorageSensor                       _usedSpace;

        /// <summary>
        /// Holds the write throughput sensor in bytes per second.
        /// </summary>
        private readonly StorageSensor                       _writeRate;

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private StorageDevice                       _device;

        /// <summary>
        /// Stores the known information entries used by this component.
        /// </summary>
        private IReadOnlyList<IHardwareInformation> _information;

        /// <summary>
        /// Stores the information culture name state associated with this instance.
        /// </summary>
        private string                              _informationCultureName;

        /// <summary>
        /// Stores the known state entries used by this component.
        /// </summary>
        private IReadOnlyList<IHardwareState>       _state = Array.Empty<IHardwareState>();

        /// <summary>
        /// Stores the state culture name state associated with this instance.
        /// </summary>
        private string                              _stateCultureName = string.Empty;

        /// <summary>
        /// Stores the SMART update cycle state associated with this instance.
        /// </summary>
        private int                                 _smartUpdateCycle;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Storage;

        /// <inheritdoc/>
        public string ID => _id;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                lock (_syncRoot)
                {
                    var cultureName = HardwareLocalization.CurrentCulture.Name;

                    if (!StringComparer.Ordinal.Equals(_informationCultureName, cultureName))
                    {
                        _information            = StorageHardwareInformationFactory.Create(_id, _device);
                        _informationCultureName = cultureName;
                    }

                    return _information;
                }
            }
        }

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; } = true;

        /// <inheritdoc/>
        public string Manufacturer
        {
            get
            {
                lock (_syncRoot)
                {
                    return _manufacturer;
                }
            }
        }

        /// <inheritdoc/>
        public string Model
        {
            get
            {
                lock (_syncRoot)
                {
                    return string.IsNullOrWhiteSpace(_model) ? Name : _model;
                }
            }
        }

        /// <inheritdoc/>
        public string Name
        {
            get
            {
                lock (_syncRoot)
                {
                    return string.IsNullOrWhiteSpace(_name)
                         ? SensorNameTranslation.GetText(SensorNameKey.StorageDevice)
                         : _name;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors
        {
            get
            {
                lock (_syncRoot)
                {
                    return _sensorLifecycle.Sensors.ToArray();
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareState> State
        {
            get
            {
                lock (_syncRoot)
                {
                    var cultureName = GetStateCultureName();

                    if (!StringComparer.Ordinal.Equals(_stateCultureName, cultureName))
                    {
                        UpdateState(cultureName);
                    }

                    return _state;
                }
            }
        }

        /// <inheritdoc/>
        public string SerialNumber
        {
            get
            {
                lock (_syncRoot)
                {
                    return _serialNumber;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <summary>
        /// Gets the snapshot.
        /// </summary>
        public StorageDevice Snapshot
        {
            get
            {
                lock (_syncRoot)
                {
                    return StorageDeviceCloneHelper.Clone(_device);
                }
            }
        }

        /// <summary>
        /// Gets the stable key.
        /// </summary>
        internal string StableKey
        {
            get
            {
                lock (_syncRoot)
                {
                    return StorageDeviceIdentityMatcher.GetStableKey(_device);
                }
            }
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public string GetReport()
        {
            return StorageHardwareReportBuilder.Build(Snapshot);
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            lock (_syncRoot)
            {
                ++_smartUpdateCycle;

                // SMART and probe traffic is comparatively expensive, so refresh it at a slower configured cadence.
                var refreshSmart = _smartUpdateCycle >= _options.SmartUpdateCycleInterval;

                try
                {
                    var runtime = _deviceAccess as StorageRuntime
                        ?? (_deviceAccess as DriverStorageDeviceAccess)?.Runtime
                        ?? Storage.DefaultRuntime;

                    var refreshPartitions = runtime.IsPartitionRefreshDue(_device);

                    _deviceAccess.Refresh(
                        _device,
                        refreshSmart,
                        refreshPartitions,
                        refreshSmart);

                    // Probe and partition refreshes may change the state rows.
                    if (refreshSmart || refreshPartitions)
                    {
                        UpdateState(GetStateCultureName());
                    }

                    UpdateTransferRates();
                    UpdateSensorValues();

                    LastRefreshSucceeded = !_device.LastProbeInterrupted;

                    if (refreshSmart)
                    {
                        _smartUpdateCycle = 0;
                    }
                }
                catch
                {
                    // Keep the hardware instance alive but mark existing sensors missing until the device responds again.
                    LastRefreshSucceeded = false;

                    _transferRateSampler?.Reset();
                    ClearTransferRates();

                    _sensorLifecycle.MarkAllMissing();
                }
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Applies snapshot.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        internal void ApplySnapshot(StorageDevice device)
        {
            ApplySnapshot(device, false);
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies snapshot.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="resetRefreshSchedule">The reset refresh schedule used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="device"/> is invalid.</exception>
        private void ApplySnapshot(StorageDevice device, bool resetRefreshSchedule)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            var stableKey = StorageDeviceIdentityMatcher.GetStableKey(device);

            if (!StringComparer.OrdinalIgnoreCase.Equals(stableKey, StableKeyOrEmpty()))
            {
                if (_device != null)
                {
                    throw new ArgumentException("The snapshot belongs to a different storage device.", nameof(device));
                }
            }

            lock (_syncRoot)
            {
                if (_transferRateSampler?.ResetIfSourceChanged(device) == true)
                {
                    ClearTransferRates();
                }

                // Clone under the state lock so probe threads cannot mutate the snapshot exposed to readers.
                _device = StorageDeviceCloneHelper.Clone(device);

                UpdateState(GetStateCultureName());
                UpdateSensorValues();

                LastRefreshSucceeded = !_device.LastProbeInterrupted;

                if (resetRefreshSchedule)
                {
                    _smartUpdateCycle = 0;
                }
            }
        }

        /// <summary>
        /// Creates sensor.
        /// </summary>
        /// <param name="idSuffix">The ID suffix used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <returns>A new sensor instance.</returns>
        private StorageSensor CreateSensor(string idSuffix, SensorNameKey nameKey, SensorType sensorType, string unit)
        {
            return new StorageSensor(
                HardwareIDUtilities.CombineSegments(_id, HardwareIDSegments.Sensor, idSuffix),
                new LocalizedSensorName(nameKey),
                sensorType,
                unit);
        }

        /// <summary>
        /// Processes stable key or empty for the storage hardware component.
        /// </summary>
        /// <returns>The value produced by stable key or empty.</returns>
        private string StableKeyOrEmpty()
        {
            lock (_syncRoot)
            {
                return _device == null
                     ? string.Empty
                     : StorageDeviceIdentityMatcher.GetStableKey(_device);
            }
        }

        /// <summary>
        /// Rebuilds the localized health, partition and SMART state rows.
        /// </summary>
        /// <param name="cultureName">The culture key used by the state rows.</param>
        private void UpdateState(string cultureName)
        {
            _state            = StorageHardwareStateFactory.Create(_id, _device);
            _stateCultureName = cultureName;
        }

        /// <summary>
        /// Updates throughput from the latest operating-system counter sample.
        /// </summary>
        private void UpdateTransferRates()
        {
            if (_transferRateSampler != null && _transferRateSampler.TrySample(_device, out var readRate, out var writeRate))
            {
                _readRate .Value = readRate;
                _writeRate.Value = writeRate;
            }
            else
            {
                ClearTransferRates();
            }
        }

        /// <summary>
        /// Clears the current read and write throughput readings.
        /// </summary>
        private void ClearTransferRates()
        {
            _readRate .Value = null;
            _writeRate.Value = null;
        }

        /// <summary>
        /// Publishes current sensor values and advances the sensor lifecycle.
        /// </summary>
        private void UpdateSensorValues()
        {
            _temperature.Value = _device.Temperature;
            _health.Value      = _device.Health;

            _freeSpace.Value   = _device.TotalPartitionFreeSpaceBytes;
            _usedSpace.Value   = _device.GetUsedSpacePercent();
            _hostReads.Value   = _device.HostReads;
            _hostWrites.Value  = _device.HostWrites;

            _sensorLifecycle.Synchronize(_sensorCandidates);
        }

        /// <summary>
        /// Retrieves state culture name.
        /// </summary>
        /// <returns>The requested state culture name.</returns>
        private static string GetStateCultureName()
        {
            return HardwareLocalization.CurrentCulture.Name + "|" + Storage.ResourceCulture.Name;
        }

        #endregion
    }
}
