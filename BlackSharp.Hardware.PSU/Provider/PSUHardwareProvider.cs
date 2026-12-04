// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Models;
using BlackSharp.Hardware.PSU.Protocols;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;
using System.Runtime.InteropServices;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.PSU.Provider.PSUHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.PSU.Provider
{
    /// <summary>
    /// Provides PSU hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class PSUHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareRediscoveryNotifier,
        IHardwareChangeNotifier<PSUHardware>,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PSUHardwareProvider"/> class.
        /// </summary>
        public PSUHardwareProvider()
            : this(new PSUHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PSUHardwareProvider"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="options"/> is outside the supported range.
        /// </exception>
        public PSUHardwareProvider(PSUHardwareProviderOptions options)
            : this(options, null, null, null, true)
        {
        }

        /// <summary>
        /// Initializes a provider with sources for HID, serial and USBXpress device descriptors.
        /// </summary>
        /// <param name="options">The PSU discovery settings.</param>
        /// <param name="hidEnumerator">The HID endpoint source.</param>
        /// <param name="serialEnumerator">The serial endpoint source.</param>
        /// <param name="usbXpressEnumerator">The USBXpress endpoint source.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the options or an endpoint source is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for a nonpositive I/O timeout or an invalid fan threshold.</exception>
        internal PSUHardwareProvider(
            PSUHardwareProviderOptions options,
            IHIDDeviceEnumerator hidEnumerator,
            ISerialDeviceEnumerator serialEnumerator,
            IUSBXpressDeviceEnumerator usbXpressEnumerator)
            : this(
                options,
                hidEnumerator       ?? throw new ArgumentNullException(nameof(hidEnumerator)),
                serialEnumerator    ?? throw new ArgumentNullException(nameof(serialEnumerator)),
                usbXpressEnumerator ?? throw new ArgumentNullException(nameof(usbXpressEnumerator)),
                false)
        {
        }

        /// <summary>
        /// Validates the options and configures the endpoint sources.
        /// </summary>
        /// <param name="options">The PSU discovery settings.</param>
        /// <param name="hidEnumerator">The injected HID endpoint source.</param>
        /// <param name="serialEnumerator">The injected serial endpoint source.</param>
        /// <param name="usbXpressEnumerator">The injected USBXpress endpoint source.</param>
        /// <param name="useLocalEnumeration">Whether to enumerate local devices.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for a nonpositive I/O timeout or an invalid fan threshold.</exception>
        private PSUHardwareProvider(
            PSUHardwareProviderOptions options,
            IHIDDeviceEnumerator hidEnumerator,
            ISerialDeviceEnumerator serialEnumerator,
            IUSBXpressDeviceEnumerator usbXpressEnumerator,
            bool useLocalEnumeration)
        {
            _options = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            if (_options.IOTimeoutMilliseconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "The I/O timeout must be greater than zero.");
            }

            ValidateFanControlThreshold(_options.CorsairHIDZeroRPMDutyThresholdPercent      , nameof(options.CorsairHIDZeroRPMDutyThresholdPercent      ));
            ValidateFanControlThreshold(_options.CorsairUSBXpressZeroRPMDutyThresholdPercent, nameof(options.CorsairUSBXpressZeroRPMDutyThresholdPercent));

            _deviceList          = useLocalEnumeration ? HIDDeviceList.Local             : null;
            _hidEnumerator       = useLocalEnumeration ? _deviceList                     : hidEnumerator;
            _serialEnumerator    = useLocalEnumeration ? SerialDeviceEnumerator.Local    : serialEnumerator;
            _usbXpressEnumerator = useLocalEnumeration ? new USBXpressDeviceEnumerator() : usbXpressEnumerator;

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
        private readonly HIDDeviceList                      _deviceList;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly PSUHardwareProviderOptions         _options;

        /// <summary>
        /// Supplies the HID endpoints to inspect.
        /// </summary>
        private readonly IHIDDeviceEnumerator               _hidEnumerator;

        /// <summary>
        /// Supplies the serial endpoints to inspect.
        /// </summary>
        private readonly ISerialDeviceEnumerator            _serialEnumerator;

        /// <summary>
        /// Supplies the USBXpress endpoints to inspect.
        /// </summary>
        private readonly IUSBXpressDeviceEnumerator         _usbXpressEnumerator;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<PSUHardware> _hardwareChangeTracker = new();

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<PSUHardware> Hardware => _hardwareChangeTracker.Hardware;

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
            return DiscoverPSUHardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers PSU hardware.
        /// </summary>
        /// <returns>The discover PSU hardware entries.</returns>
        public IReadOnlyList<PSUHardware> DiscoverPSUHardware()
        {
            var result = DiscoverPSUHardwareCore();
            var changes = _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<PSUHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Internal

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
        /// Determines whether USB xpress discovery.
        /// </summary>
        /// <param name="platform">The platform used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool SupportsUSBXpressDiscovery(OSPlatform platform)
        {
            return platform.Equals(OSPlatform.Windows)
                || platform.Equals(OSPlatform.Linux);
        }

        #endregion

        #region Private

        /// <summary>
        /// Discovers PSU hardware core.
        /// </summary>
        /// <returns>The discover PSU hardware core entries.</returns>
        private IReadOnlyList<PSUHardware> DiscoverPSUHardwareCore()
        {
            ClearPerformanceMeasurements();

            var result      = new List<PSUHardware>();
            var hardwareIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var existingByID = _hardwareChangeTracker.Hardware
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.ID))
                .ToDictionary(item => item.ID, StringComparer.OrdinalIgnoreCase);

            var isWindows = PlatformOperatingSystem.IsWindows();
            var isLinux   = PlatformOperatingSystem.IsLinux();

            if (!isWindows && !isLinux)
            {
                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PSUHardwareProvider),
                    "PSU discovery skipped on an unsupported operating system.");

                return result;
            }

            var platform = isWindows ? OSPlatform.Windows : OSPlatform.Linux;

            if (_options.IncludeHIDDevices)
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
                    // HID enumeration is best-effort because other PSU transports may still be available.
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(PSUHardwareProvider),
                        "HID PSU enumeration failed; other transports will still be probed.", ex);
                }

                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PSUHardwareProvider),
                    $"HID PSU enumeration returned {hidDevices.Length} candidate(s).");

                int hidIndex = 0;

                // Probe every HID candidate and retain only devices recognized by a PSU protocol.
                foreach (var hidDevice in hidDevices)
                {
                    var deviceName = "HID " + hidIndex++;

                    try
                    {
                        if (CorsairLinkPSUDevice.IsController(hidDevice))
                        {
                            var devices = MeasurePerformance(
                                deviceName + " CorsairLinkDiscover",
                                () => CorsairLinkPSUDevice.Discover(hidDevice, _options));

                            // Reconcile each detected PSU device with an existing hardware instance or create a new wrapper.
                            foreach (var device in devices)
                            {
                                if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                                {
                                    continue;
                                }

                                TryAddHardwareDevice(
                                    result,
                                    hardwareIDs,
                                    device,
                                    deviceName,
                                    currentDevice => new PSUHardware(currentDevice),
                                    hardware => hardware.Refresh(),
                                    HardwareLog.Logger);
                            }
                        }
                        else
                        {
                            var device = MeasurePerformance(
                                deviceName + " CreateDevice",
                                () => PSUDeviceFactory.Create(hidDevice, _options));

                            if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                            {
                                continue;
                            }

                            TryAddHardwareDevice(
                                result,
                                hardwareIDs,
                                device,
                                deviceName,
                                currentDevice => new PSUHardware(currentDevice),
                                hardware => hardware.Refresh(),
                                HardwareLog.Logger);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Ignore only the device that could not be identified and continue enumeration.
                        HardwareLog.Logger?.Log(LogLevel.Warn, nameof(PSUHardwareProvider),
                            $"HID PSU candidate #{hidIndex - 1} could not be identified.", ex);
                    }
                }
            }

            if (_options.IncludeUSBXpressDevices
             && SupportsUSBXpressDiscovery(platform))
            {
                try
                {
                    var usbXpressDevices = MeasurePerformance("EnumerateUSBXpressDevices", _usbXpressEnumerator.GetDevices);

                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PSUHardwareProvider),
                        $"USBXpress PSU enumeration returned {usbXpressDevices.Count} candidate(s).");

                    int usbXpressIndex = 0;

                    // Probe every USBXpress candidate and isolate transport failures to the individual PSU.
                    foreach (var usbXpressDevice in usbXpressDevices)
                    {
                        var deviceName = "USBXpress " + usbXpressIndex++;
                        var device = MeasurePerformance(
                            deviceName + " CreateDevice",
                            () => PSUDeviceFactory.Create(usbXpressDevice, _options));

                        if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                        {
                            continue;
                        }

                        TryAddHardwareDevice(
                            result,
                            hardwareIDs,
                            device,
                            deviceName,
                            currentDevice => new PSUHardware(currentDevice),
                            hardware => hardware.Refresh(),
                            HardwareLog.Logger);
                    }
                }
                catch (Exception ex)
                {
                    // USBXpress enumeration failure must not prevent discovery through other transports.
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(PSUHardwareProvider),
                        "USBXpress PSU discovery failed; other transports will still be probed.", ex);
                }
            }

            if (_options.IncludeSerialDevices
             && SupportsSerialDiscovery(platform))
            {
                try
                {
                    var serialDevices = MeasurePerformance(
                        "EnumerateSerialDevices",
                        () => GetSerialDevices()
                            .Where(item => PSUSerialHardwareIDs.IsHighSpeedSerial(item.HardwareID))
                            .ToArray());

                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PSUHardwareProvider),
                        $"Serial PSU enumeration returned {serialDevices.Length} candidate(s).");

                    int serialIndex = 0;

                    // Probe every supported high-speed serial endpoint for a matching PSU protocol.
                    foreach (var serialDevice in serialDevices)
                    {
                        var deviceName = "Serial " + serialIndex++;
                        var device = MeasurePerformance(
                            deviceName + " CreateDevice",
                            () => PSUDeviceFactory.Create(serialDevice, _options));

                        if (TryReuseExistingHardware(result, hardwareIDs, existingByID, device, HardwareLog.Logger))
                        {
                            continue;
                        }

                        TryAddHardwareDevice(
                            result,
                            hardwareIDs,
                            device,
                            deviceName,
                            currentDevice => new PSUHardware(currentDevice),
                            hardware => hardware.Refresh(),
                            HardwareLog.Logger);
                    }
                }
                catch (Exception ex)
                {
                    // Serial enumeration failure must not prevent discovery through other transports.
                    HardwareLog.Logger?.Log(LogLevel.Warn, nameof(PSUHardwareProvider),
                        "Serial PSU discovery failed.", ex);
                }
            }

            HardwareLog.Logger?.Log(LogLevel.Debug, nameof(PSUHardwareProvider),
                $"PSU discovery completed with {result.Count} hardware item(s).");

            return result;
        }

        /// <summary>
        /// Gets HID endpoints, using the shared cache for local discovery.
        /// </summary>
        /// <returns>The HID endpoint descriptors.</returns>
        private IReadOnlyList<HIDDevice> GetHIDDevices()
        {
            return _deviceList != null
                 ? HardwareDeviceEnumerationCache.GetOrCreate(
                     HardwareDeviceEnumerationCache.HIDDevices,
                     _hidEnumerator.GetDevices)
                 : _hidEnumerator.GetDevices();
        }

        /// <summary>
        /// Gets serial endpoints, using the shared cache for local discovery.
        /// </summary>
        /// <returns>The serial endpoint descriptors.</returns>
        private IReadOnlyList<SerialDeviceInfo> GetSerialDevices()
        {
            return _deviceList != null
                 ? HardwareDeviceEnumerationCache.GetOrCreate(
                     HardwareDeviceEnumerationCache.SerialDevices,
                     _serialEnumerator.GetDevices)
                 : _serialEnumerator.GetDevices();
        }

        /// <summary>
        /// Handles device list changed notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        private void OnDeviceListChanged(object sender, EventArgs e)
        {
            if (!_disposed)
            {
                HardwareDeviceEnumerationCache.Invalidate(HardwareDeviceEnumerationCache.HIDDevices   );
                HardwareDeviceEnumerationCache.Invalidate(HardwareDeviceEnumerationCache.SerialDevices);

                RediscoveryRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Validates fan control threshold.
        /// </summary>
        /// <param name="thresholdPercent">The threshold percent used by the operation.</param>
        /// <param name="parameterName">The parameter name used by the operation.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the operation cannot be completed.</exception>
        private static void ValidateFanControlThreshold(int thresholdPercent, string parameterName)
        {
            if (thresholdPercent < 1 || thresholdPercent > 99)
            {
                throw new ArgumentOutOfRangeException(parameterName, "The zero-RPM duty threshold must be between 1 and 99 percent.");
            }
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<PSUHardware>> HardwareChanged;

        /// <inheritdoc/>
        public event EventHandler RediscoveryRequested;

        #endregion
    }
}
