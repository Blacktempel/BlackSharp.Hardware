// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.PowerMonitor.Devices;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Models;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.PowerMonitor.Provider.PowerMonitorHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.PowerMonitor.Provider
{
    /// <summary>
    /// Provides power monitor hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class PowerMonitorHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IPeriodicHardwareRediscoveryProvider,
        IHardwareRediscoveryNotifier,
        IHardwareChangeNotifier<PowerMonitorHardware>,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerMonitorHardwareProvider"/> class.
        /// </summary>
        public PowerMonitorHardwareProvider()
            : this(new PowerMonitorHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerMonitorHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="options"/> is outside the supported range.
        /// </exception>
        public PowerMonitorHardwareProvider(PowerMonitorHardwareProviderOptions options)
            : this(options, null, null, null, true)
        {
        }

        /// <summary>
        /// Initializes a provider with supplied discovery sources.
        /// </summary>
        /// <param name="options">The power-monitor discovery settings.</param>
        /// <param name="hidDeviceEnumerator">The source of HID endpoint descriptors.</param>
        /// <param name="serialDeviceEnumerator">The source of serial endpoint descriptors.</param>
        /// <param name="deviceFactory">The factory to use for enumerated endpoints, or <see langword="null"/> for the local protocol factory.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the options or either endpoint enumerator is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the I/O timeout is not positive.</exception>
        internal PowerMonitorHardwareProvider(
            PowerMonitorHardwareProviderOptions options,
            IHIDDeviceEnumerator hidDeviceEnumerator,
            ISerialDeviceEnumerator serialDeviceEnumerator,
            IPowerMonitorDeviceFactory deviceFactory = null)
            : this(options, hidDeviceEnumerator, serialDeviceEnumerator, deviceFactory, false)
        {
        }

        /// <summary>
        /// Initializes the discovery sources and subscribes to local HID changes when requested.
        /// </summary>
        /// <param name="options">The power-monitor discovery settings.</param>
        /// <param name="hidDeviceEnumerator">The HID source used when local discovery is disabled.</param>
        /// <param name="serialDeviceEnumerator">The serial source used when local discovery is disabled.</param>
        /// <param name="deviceFactory">The protocol factory for enumerated endpoints, or <see langword="null"/> for the local protocol factory.</param>
        /// <param name="useLocalDevices">Whether to discover endpoints on this computer.</param>
        private PowerMonitorHardwareProvider(
            PowerMonitorHardwareProviderOptions options,
            IHIDDeviceEnumerator hidDeviceEnumerator,
            ISerialDeviceEnumerator serialDeviceEnumerator,
            IPowerMonitorDeviceFactory deviceFactory,
            bool useLocalDevices)
        {
            _options = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            if (_options.IOTimeoutMilliseconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "The I/O timeout must be greater than zero.");
            }

            _deviceFactory          = deviceFactory   ?? new PowerMonitorDeviceFactory();
            _deviceList             = useLocalDevices ? HIDDeviceList.Local : null;
            _hidDeviceEnumerator    = _deviceList ?? hidDeviceEnumerator ?? throw new ArgumentNullException(nameof(hidDeviceEnumerator));
            _serialDeviceEnumerator = useLocalDevices
                ? SerialDeviceEnumerator.Local
                : serialDeviceEnumerator ?? throw new ArgumentNullException(nameof(serialDeviceEnumerator));

            if (_deviceList != null)
            {
                _deviceList.Changed += OnDeviceListChanged;
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Creates device implementations for enumerated endpoints.
        /// </summary>
        private readonly IPowerMonitorDeviceFactory                   _deviceFactory;

        /// <summary>
        /// Stores the optional HID change source.
        /// </summary>
        private readonly HIDDeviceList                               _deviceList;

        /// <summary>
        /// Supplies HID endpoints to inspect.
        /// </summary>
        private readonly IHIDDeviceEnumerator                        _hidDeviceEnumerator;

        /// <summary>
        /// Supplies serial endpoints to inspect.
        /// </summary>
        private readonly ISerialDeviceEnumerator                     _serialDeviceEnumerator;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly PowerMonitorHardwareProviderOptions         _options;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<PowerMonitorHardware> _hardwareChangeTracker = new();

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool                                                 _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<PowerMonitorHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (_deviceList != null)
            {
                _deviceList.Changed -= OnDeviceListChanged;
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverPowerMonitorHardware().Cast<IHardware>().ToArray();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> RediscoverHardware()
        {
            return DiscoverHardware();
        }

        /// <summary>
        /// Discovers power monitor hardware.
        /// </summary>
        /// <returns>The discover power monitor hardware entries.</returns>
        public IReadOnlyList<PowerMonitorHardware> DiscoverPowerMonitorHardware()
        {
            var result = DiscoverPowerMonitorHardwareCore();
            var changes =
                _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<PowerMonitorHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Handles device list changed notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        internal void OnDeviceListChanged(object sender, EventArgs e)
        {
            if (!_disposed)
            {
                if (_deviceList != null)
                {
                    HardwareDeviceEnumerationCache.Invalidate(HardwareDeviceEnumerationCache.HIDDevices   );
                    HardwareDeviceEnumerationCache.Invalidate(HardwareDeviceEnumerationCache.SerialDevices);
                }

                RediscoveryRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads HID endpoints from the local cache or the supplied source.
        /// </summary>
        /// <returns>The enumerated HID endpoints.</returns>
        private IReadOnlyList<HIDDevice> GetHIDDevices()
        {
            return _deviceList != null
                 ? HardwareDeviceEnumerationCache.GetOrCreate(
                     HardwareDeviceEnumerationCache.HIDDevices,
                     _hidDeviceEnumerator.GetDevices)
                 : _hidDeviceEnumerator.GetDevices();
        }

        /// <summary>
        /// Reads serial endpoints from the local cache or the supplied source.
        /// </summary>
        /// <returns>The enumerated serial endpoints.</returns>
        private IReadOnlyList<SerialDeviceInfo> GetSerialDevices()
        {
            return _deviceList != null
                 ? HardwareDeviceEnumerationCache.GetOrCreate(
                     HardwareDeviceEnumerationCache.SerialDevices,
                     _serialDeviceEnumerator.GetDevices)
                 : _serialDeviceEnumerator.GetDevices();
        }

        /// <summary>
        /// Discovers power monitor hardware core.
        /// </summary>
        /// <returns>The discover power monitor hardware core entries.</returns>
        private IReadOnlyList<PowerMonitorHardware> DiscoverPowerMonitorHardwareCore()
        {
            ClearPerformanceMeasurements();

            var result      = new List<PowerMonitorHardware>();
            var hardwareIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var existingByID = _hardwareChangeTracker.Hardware
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.ID))
                .ToDictionary(item => item.ID, StringComparer.OrdinalIgnoreCase);

            var isWindows = PlatformOperatingSystem.IsWindows();
            var isLinux   = PlatformOperatingSystem.IsLinux();

            if (!isWindows && !isLinux)
            {
                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PowerMonitorHardwareProvider),
                    "Power-monitor discovery skipped on an unsupported operating system.");

                return result;
            }

            if (_options.IncludeHIDDevices)
            {
                var hidDevices = Array.Empty<HIDDevice>();

                // HID enumeration can fail independently of the remaining power-monitor discovery paths.
                try
                {
                    hidDevices = MeasurePerformance(
                        nameof(GetHIDDevices),
                        () => GetHIDDevices().ToArray());
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(PowerMonitorHardwareProvider),
                        "HID power-monitor enumeration failed; serial discovery will continue.", ex);
                }

                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PowerMonitorHardwareProvider),
                    $"HID power-monitor enumeration returned {hidDevices.Length} candidate(s).");

                int index = 0;

                // Probe every HID candidate and retain devices recognized by a power-monitor protocol.
                foreach (var hidDevice in hidDevices)
                {
                    var deviceName = "HID " + index++;

                    // A malformed HID power-monitor candidate must not prevent later interfaces from being probed.
                    try
                    {
                        var device = MeasurePerformance(
                            deviceName + " CreateDevice",
                            () => _deviceFactory.Create(hidDevice, _options));

                        if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                        {
                            continue;
                        }

                        TryAddHardwareDevice(
                            result,
                            hardwareIDs,
                            device,
                            deviceName,
                            currentDevice => new PowerMonitorHardware(currentDevice),
                            hardware => hardware.Refresh(),
                            HardwareLog.Logger);
                    }
                    catch (Exception ex)
                    {
                        HardwareLog.Logger?.Log(LogLevel.Warn, nameof(PowerMonitorHardwareProvider),
                            $"HID power-monitor candidate #{index - 1} could not be identified.", ex);
                    }
                }
            }

            if (_options.IncludeSerialDevices)
            {
                try
                {
                    var serialDevices = MeasurePerformance(
                        "EnumerateSerialDevices",
                        () => GetSerialDevices()
                            .Where(item =>
                                PowerMonitorSerialHardwareIDs.IsThermalGrizzlyWireView(item.HardwareID))
                            .ToArray());

                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PowerMonitorHardwareProvider),
                        $"Serial power-monitor enumeration returned {serialDevices.Length} candidate(s).");

                    int index = 0;

                    // Probe each supported serial endpoint for a Thermal Grizzly power monitor.
                    foreach (var serialDevice in serialDevices)
                    {
                        var deviceName = "Serial " + index++;
                        var device = MeasurePerformance(
                            deviceName + " CreateDevice",
                            () => _deviceFactory.Create(serialDevice, _options));

                        if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                        {
                            continue;
                        }

                        TryAddHardwareDevice(
                            result,
                            hardwareIDs,
                            device,
                            deviceName,
                            currentDevice => new PowerMonitorHardware(currentDevice),
                            hardware => hardware.Refresh(),
                            HardwareLog.Logger);
                    }
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(PowerMonitorHardwareProvider),
                        "Serial power-monitor discovery failed.", ex);
                }
            }

            HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PowerMonitorHardwareProvider),
                $"Power-monitor discovery completed with {result.Count} hardware item(s).");

            return result;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<PowerMonitorHardware>> HardwareChanged;

        /// <inheritdoc/>
        public event EventHandler RediscoveryRequested;

        #endregion
    }
}
