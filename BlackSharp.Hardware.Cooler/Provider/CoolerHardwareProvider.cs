// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Interop;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Protocols.Asetek;
using BlackSharp.Hardware.Cooler.Protocols.FanPico;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;
using System.Runtime.InteropServices;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Cooler.Provider.CoolerHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Cooler.Provider
{
    /// <summary>
    /// Provides cooler hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class CoolerHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareRediscoveryNotifier,
        IHardwareChangeNotifier<CoolerHardware>,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CoolerHardwareProvider"/> class.
        /// </summary>
        public CoolerHardwareProvider()
            : this(new CoolerHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CoolerHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="options"/> is outside the supported range.
        /// </exception>
        public CoolerHardwareProvider(CoolerHardwareProviderOptions options)
            : this(
                options,
                null,
                null,
                new AsetekHydroDiscovery(),
                true)
        {
        }

        /// <summary>
        /// Initializes a provider with supplied discovery sources.
        /// </summary>
        /// <param name="options">The cooler discovery settings.</param>
        /// <param name="hidDeviceEnumerator">The source of HID endpoint descriptors.</param>
        /// <param name="serialDeviceEnumerator">The source of serial endpoint descriptors.</param>
        /// <param name="asetekDiscovery">The optional Asetek USB discovery source.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the options or either endpoint enumerator is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the I/O timeout is not positive.</exception>
        internal CoolerHardwareProvider(
            CoolerHardwareProviderOptions options,
            IHIDDeviceEnumerator hidDeviceEnumerator,
            ISerialDeviceEnumerator serialDeviceEnumerator,
            IAsetekHydroDiscovery asetekDiscovery = null)
            : this(options, hidDeviceEnumerator, serialDeviceEnumerator, asetekDiscovery, false)
        {
        }

        /// <summary>
        /// Initializes the discovery sources and subscribes to local HID changes when requested.
        /// </summary>
        /// <param name="options">The cooler discovery settings.</param>
        /// <param name="hidDeviceEnumerator">The HID source used when local discovery is disabled.</param>
        /// <param name="serialDeviceEnumerator">The serial source used when local discovery is disabled.</param>
        /// <param name="asetekDiscovery">The optional Asetek USB discovery source.</param>
        /// <param name="useLocalDevices">Whether to discover endpoints on this computer.</param>
        private CoolerHardwareProvider(
            CoolerHardwareProviderOptions options,
            IHIDDeviceEnumerator hidDeviceEnumerator,
            ISerialDeviceEnumerator serialDeviceEnumerator,
            IAsetekHydroDiscovery asetekDiscovery,
            bool useLocalDevices)
        {
            _options = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            _asetekDiscovery = asetekDiscovery;

            if (_options.IOTimeoutMilliseconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "The I/O timeout must be greater than zero.");
            }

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
        /// Stores the optional HID change source.
        /// </summary>
        private readonly HIDDeviceList                         _deviceList;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly CoolerHardwareProviderOptions         _options;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<CoolerHardware> _hardwareChangeTracker = new();

        /// <summary>
        /// Supplies HID endpoints to inspect.
        /// </summary>
        private readonly IHIDDeviceEnumerator                  _hidDeviceEnumerator;

        /// <summary>
        /// Supplies serial endpoints to inspect.
        /// </summary>
        private readonly ISerialDeviceEnumerator               _serialDeviceEnumerator;

        /// <summary>
        /// Supplies Asetek USB candidates and cooler instances.
        /// </summary>
        private readonly IAsetekHydroDiscovery                 _asetekDiscovery;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool                                           _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<CoolerHardware> Hardware => _hardwareChangeTracker.Hardware;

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
            return DiscoverCoolerHardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers cooler hardware.
        /// </summary>
        /// <returns>The discover cooler hardware entries.</returns>
        public IReadOnlyList<CoolerHardware> DiscoverCoolerHardware()
        {
            var result = DiscoverCoolerHardwareCore(null);
            var changes = _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<CoolerHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Determines whether HID discovery.
        /// </summary>
        /// <param name="platform">The platform used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool SupportsHIDDiscovery(OSPlatform platform)
        {
            return platform.Equals(OSPlatform.Windows)
                || platform.Equals(OSPlatform.Linux);
        }

        /// <summary>
        /// Determines whether direct Asetek USB discovery is available.
        /// </summary>
        /// <param name="platform">The platform used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when direct Asetek USB discovery is available; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool SupportsAsetekUSBDiscovery(OSPlatform platform)
        {
            return platform.Equals(OSPlatform.Linux);
        }

        /// <summary>
        /// Determines whether serial discovery.
        /// </summary>
        /// <param name="platform">The platform used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool SupportsSerialDiscovery(OSPlatform platform)
        {
            return platform.Equals(OSPlatform.Windows)
                || platform.Equals(OSPlatform.Linux);
        }

        /// <summary>
        /// Selects only serial devices whose protocols can be safely identity-probed.
        /// </summary>
        /// <param name="device">The enumerated serial port.</param>
        /// <param name="options">The configured protocol and port filters.</param>
        /// <returns>Whether the port is a supported discovery candidate.</returns>
        internal static bool IsSupportedSerialCandidate(SerialDeviceInfo device, CoolerHardwareProviderOptions options)
        {
            return device != null && options != null
                && (options.IncludeEKDevices && CoolerSerialHardwareIDs.IsEKLoopControl(device.HardwareID)
                    || options.IncludeGenericControllerDevices
                    && FanPicoDevice.IsCandidate(device, options.FanPicoPortName));
        }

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

        /// <summary>
        /// Discovers cooler hardware for an explicit platform boundary.
        /// </summary>
        /// <param name="platform">The platform to use for discovery.</param>
        /// <returns>The discovered cooler hardware.</returns>
        internal IReadOnlyList<CoolerHardware> DiscoverCoolerHardwareCore(OSPlatform? platform)
        {
            return DiscoverCoolerHardwareCoreImplementation(platform);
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
        /// Discovers cooler hardware core.
        /// </summary>
        /// <returns>The discover cooler hardware core entries.</returns>
        private IReadOnlyList<CoolerHardware> DiscoverCoolerHardwareCoreImplementation(OSPlatform? platformOverride)
        {
            ClearPerformanceMeasurements();

            var result       = new List<CoolerHardware>();
            var hardwareIDs  = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var platform     = platformOverride ?? GetCurrentPlatform();

            var existingByID = _hardwareChangeTracker.Hardware
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.ID))
                .ToDictionary(item => item.ID, StringComparer.OrdinalIgnoreCase);

            if (!platform.HasValue)
            {
                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerHardwareProvider),
                    "Cooler discovery skipped on an unsupported operating system.");

                return result;
            }

            if (_options.IncludeHIDDevices
             && SupportsHIDDiscovery(platform.Value))
            {
                var hidDevices = Array.Empty<HIDDevice>();

                try
                {
                    hidDevices = MeasurePerformance(
                        nameof(GetHIDDevices),
                        () => GetHIDDevices().ToArray());
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(CoolerHardwareProvider),
                        "HID cooler enumeration failed; other transports will still be probed.", ex);

                    hidDevices = Array.Empty<HIDDevice>();
                }

                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerHardwareProvider),
                    $"HID cooler enumeration returned {hidDevices.Length} candidate(s).");

                int hidIndex = 0;

                // Probe every HID candidate, reusing established hardware when its identity remains valid.
                foreach (var hidDevice in hidDevices)
                {
                    var deviceName = "HID " + hidIndex++;

                    try
                    {
                        var device = MeasurePerformance(
                            deviceName + " CreateDevice",
                            () => CoolerDeviceFactory.Create(hidDevice, _options));

                        if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                        {
                            continue;
                        }

                        TryAddHardwareDevice(
                            result,
                            hardwareIDs,
                            device,
                            deviceName,
                            currentDevice => new CoolerHardware(currentDevice),
                            hardware => hardware.Refresh(),
                            HardwareLog.Logger);
                    }
                    catch (Exception ex)
                    {
                        // Ignore only the HID interface that could not be identified.
                        HardwareLog.Logger?.Log(LogLevel.Warn, nameof(CoolerHardwareProvider),
                            $"HID cooler candidate #{hidIndex - 1} could not be identified.", ex);
                    }
                }
            }

            if (_options.IncludeAsetekDevices
             && _asetekDiscovery != null
             && SupportsAsetekUSBDiscovery(platform.Value))
            {
                IReadOnlyList<USBDeviceInfo> asetekDevices;

                try
                {
                    asetekDevices = MeasurePerformance(
                        "EnumerateAsetekUSBDevices",
                        _asetekDiscovery.GetDevices);
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(CoolerHardwareProvider),
                        "Asetek USB cooler enumeration failed; other transports will still be probed.", ex);

                    asetekDevices = Array.Empty<USBDeviceInfo>();
                }

                asetekDevices ??= Array.Empty<USBDeviceInfo>();

                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerHardwareProvider),
                    $"Asetek USB cooler enumeration returned {asetekDevices.Count} candidate(s).");

                int asetekIndex = 0;

                // Try to create a cooler for every candidate returned by USB enumeration.
                foreach (var asetekDevice in asetekDevices)
                {
                    var deviceName = "Asetek USB " + asetekIndex++;

                    try
                    {
                        var device = _asetekDiscovery.CreateDevice(asetekDevice, _options);

                        if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                        {
                            continue;
                        }

                        TryAddHardwareDevice(
                            result,
                            hardwareIDs,
                            device,
                            deviceName,
                            currentDevice => new CoolerHardware(currentDevice),
                            hardware => hardware.Refresh(),
                            HardwareLog.Logger);
                    }
                    catch (Exception ex)
                    {
                        // Ignore only the USB interface that could not be identified or opened.
                        HardwareLog.Logger?.Log(LogLevel.Warn, nameof(CoolerHardwareProvider),
                            $"Asetek USB cooler candidate #{asetekIndex - 1} could not be opened or identified.", ex);
                    }
                }
            }

            if (_options.IncludeSerialDevices
             && SupportsSerialDiscovery(platform.Value))
            {
                IReadOnlyList<SerialDeviceInfo> serialDevices;

                try
                {
                    serialDevices = MeasurePerformance(
                        "EnumerateSerialDevices",
                        () => GetSerialDevices()
                            .Where(item => IsSupportedSerialCandidate(item, _options))
                            .ToArray());
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(CoolerHardwareProvider),
                        "Serial cooler enumeration failed.", ex);

                    serialDevices = Array.Empty<SerialDeviceInfo>();
                }

                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerHardwareProvider),
                    $"Serial cooler enumeration returned {serialDevices.Count} candidate(s).");

                int serialIndex = 0;

                // Probe every serial candidate independently so one failing controller cannot hide the others.
                foreach (var serialDevice in serialDevices)
                {
                    var deviceName = "Serial " + serialIndex++;

                    try
                    {
                        var device = MeasurePerformance(
                            deviceName + " CreateDevice",
                            () => CoolerDeviceFactory.Create(serialDevice, _options));

                        if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                        {
                            continue;
                        }

                        TryAddHardwareDevice(
                            result,
                            hardwareIDs,
                            device,
                            deviceName,
                            currentDevice => new CoolerHardware(currentDevice),
                            hardware => hardware.Refresh(),
                            HardwareLog.Logger);
                    }
                    catch (Exception ex)
                    {
                        // Ignore only the serial interface that could not be identified.
                        HardwareLog.Logger?.Log(LogLevel.Warn, nameof(CoolerHardwareProvider),
                            $"Serial cooler candidate #{serialIndex - 1} could not be identified.", ex);
                    }
                }
            }

            HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerHardwareProvider),
                $"Cooler discovery completed with {result.Count} hardware item(s).");

            return result;
        }

        /// <summary>
        /// Retrieves current platform.
        /// </summary>
        /// <returns>The requested current platform.</returns>
        private static OSPlatform? GetCurrentPlatform()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return OSPlatform.Windows;
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return OSPlatform.Linux;
            }

            if (PlatformOperatingSystem.IsMacOS())
            {
                return OSPlatform.OSX;
            }

            return null;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<CoolerHardware>> HardwareChanged;

        /// <inheritdoc/>
        public event EventHandler RediscoveryRequested;

        #endregion
    }
}
