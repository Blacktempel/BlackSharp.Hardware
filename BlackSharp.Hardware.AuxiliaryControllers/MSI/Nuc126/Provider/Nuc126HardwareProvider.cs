// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Devices;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Discovery;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles;
using BlackSharp.IO.HID;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Provider
{
    /// <summary>
    /// Provides nuc 126 hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class Nuc126HardwareProvider :
        IHardwareProvider,
        IHardwareRediscoveryNotifier,
        IHardwareChangeNotifier<Nuc126Hardware>,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126HardwareProvider"/> class.
        /// </summary>
        public Nuc126HardwareProvider()
            : this(CreateDefaultIdentityProvider(), null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126HardwareProvider"/> class.
        /// </summary>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        public Nuc126HardwareProvider(SensorLifecycleOptions sensorLifecycleOptions)
            : this(CreateDefaultIdentityProvider(), sensorLifecycleOptions)
        {
        }

        /// <summary>
        /// Initializes the provider with sensor lifecycle and diagnostic-file options.
        /// </summary>
        /// <param name="options">The provider options.</param>
        public Nuc126HardwareProvider(Nuc126HardwareProviderOptions options)
            : this(options, CreateDefaultIdentityProvider(), HIDDeviceList.Local)
        {
        }

        /// <summary>
        /// Applies the configured diagnostic file to a provider with supplied discovery sources.
        /// </summary>
        /// <param name="options">The provider options.</param>
        /// <param name="identityProvider">The mainboard identity source.</param>
        /// <param name="deviceList">The optional HID device list.</param>
        internal Nuc126HardwareProvider(
            Nuc126HardwareProviderOptions options,
            INuc126MainboardIdentityProvider identityProvider,
            HIDDeviceList deviceList)
            : this(identityProvider, options?.SensorLifecycleOptions, deviceList)
        {
            HardwareAssemblyLog<Nuc126HardwareProvider>.ConfigureFilePath(options?.LogFilePath);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126HardwareProvider"/> class.
        /// </summary>
        /// <param name="identityProvider">The identity provider used by the operation.</param>
        public Nuc126HardwareProvider(INuc126MainboardIdentityProvider identityProvider)
            : this(identityProvider, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126HardwareProvider"/> class.
        /// </summary>
        /// <param name="identityProvider">The identity provider used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identityProvider"/> is <see langword="null"/>.
        /// </exception>
        public Nuc126HardwareProvider(
            INuc126MainboardIdentityProvider identityProvider,
            SensorLifecycleOptions sensorLifecycleOptions)
            : this(identityProvider, sensorLifecycleOptions, HIDDeviceList.Local)
        {
        }

        /// <summary>
        /// Initializes the provider with a supplied board identity source plus an optional HID device list.
        /// </summary>
        /// <param name="identityProvider">The mainboard identity source.</param>
        /// <param name="sensorLifecycleOptions">The optional sensor lifecycle settings.</param>
        /// <param name="deviceList">The HID device list, or <see langword="null"/> to disable HID discovery.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identityProvider"/> is <see langword="null"/>.
        /// </exception>
        internal Nuc126HardwareProvider(
            INuc126MainboardIdentityProvider identityProvider,
            SensorLifecycleOptions sensorLifecycleOptions,
            HIDDeviceList deviceList)
        {
            _identityProvider       = identityProvider ?? throw new ArgumentNullException(nameof(identityProvider));
            _sensorLifecycleOptions = sensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions();
            _deviceList             = deviceList;

            if (_deviceList != null)
            {
                _deviceList.Changed += OnDeviceListChanged;
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the optional HID enumeration and change source.
        /// </summary>
        private readonly HIDDeviceList                         _deviceList;

        /// <summary>
        /// Stores the identity provider state associated with this instance.
        /// </summary>
        private readonly INuc126MainboardIdentityProvider      _identityProvider;

        /// <summary>
        /// Stores the sensor lifecycle options state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleOptions                _sensorLifecycleOptions;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<Nuc126Hardware> _hardwareChangeTracker = new();

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<Nuc126Hardware> Hardware => _hardwareChangeTracker.Hardware;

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
            return DiscoverNuc126Hardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers nuc 126 hardware.
        /// </summary>
        /// <returns>The discover nuc 126 hardware entries.</returns>
        public IReadOnlyList<Nuc126Hardware> DiscoverNuc126Hardware()
        {
            var result = DiscoverNuc126HardwareCore();
            var changes = _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<Nuc126Hardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Discovers nuc 126 hardware core.
        /// </summary>
        /// <returns>The discover nuc 126 hardware core entries.</returns>
        private IReadOnlyList<Nuc126Hardware> DiscoverNuc126HardwareCore()
        {
            var result = new List<Nuc126Hardware>();
            var existingByID = _hardwareChangeTracker.Hardware
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.ID))
                .ToDictionary(item => item.ID, StringComparer.OrdinalIgnoreCase);

            if (!PlatformOperatingSystem.IsWindows()
             && !PlatformOperatingSystem.IsLinux())
            {
                return result;
            }

            var identity = _identityProvider.GetIdentity();

            if (identity == null
             || !Nuc126BoardProfileRegistry.TryResolve(identity.Manufacturer, identity.ProductName, out var profile)
             || _deviceList == null)
            {
                return result;
            }

            var devices = HardwareDeviceEnumerationCache.GetOrCreate(
                    HardwareDeviceEnumerationCache.HIDDevices,
                    () => _deviceList.GetDevices().ToArray())
                .Where(device => Nuc126BoardProfileRegistry.IsSupportedDevice(device.VendorID, device.ProductID))
                .ToArray();

            // Match each supported controller to its effective board profile before reusing or creating hardware.
            foreach (var device in devices)
            {
                if (!Nuc126BoardProfileRegistry.TryGetEffectiveProductID(
                    device.VendorID,
                    device.ProductID,
                    profile,
                    out var productID))
                {
                    continue;
                }

                try
                {
                    var candidateDevice = new Nuc126Device(device, productID, profile);

                    if (existingByID.TryGetValue(candidateDevice.ID, out var existing))
                    {
                        candidateDevice.Dispose();
                        result.Add(existing);

                        break;
                    }

                    var hardware = new Nuc126Hardware(candidateDevice, _sensorLifecycleOptions);

                    hardware.Refresh();

                    if (hardware.LastRefreshSucceeded)
                    {
                        result.Add(hardware);
                        break;
                    }

                    hardware.Dispose();
                }
                catch (IOException)
                {
                    // The interface may disappear while it is being probed.
                }
                catch (UnauthorizedAccessException)
                {
                    // An interface with exclusive access is temporarily unavailable.
                }
                catch (NotSupportedException)
                {
                    // Interfaces without the required HID capabilities are skipped.
                }
            }

            return result;
        }

        /// <summary>
        /// Creates default identity provider.
        /// </summary>
        /// <returns>A new default identity provider instance.</returns>
        private static INuc126MainboardIdentityProvider CreateDefaultIdentityProvider()
        {
            return PlatformOperatingSystem.IsLinux()
                 ? new LinuxNuc126MainboardIdentityProvider()
                 : new WindowsNuc126MainboardIdentityProvider();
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
                HardwareDeviceEnumerationCache.Invalidate(HardwareDeviceEnumerationCache.HIDDevices);

                RediscoveryRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<Nuc126Hardware>> HardwareChanged;

        /// <inheritdoc/>
        public event EventHandler RediscoveryRequested;

        #endregion
    }
}
