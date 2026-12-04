// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Battery.Devices;
using BlackSharp.Hardware.Battery.Devices.Linux;
using BlackSharp.Hardware.Battery.Devices.Logitech;
using BlackSharp.Hardware.Battery.Devices.Windows;
using BlackSharp.Hardware.Battery.Hardware;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Battery.Provider.BatteryHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Battery.Provider
{
    /// <summary>
    /// Provides battery hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class BatteryHardwareProvider :
        IHardwareProvider,
        IHardwareChangeNotifier<BatteryHardware>,
        IPeriodicHardwareRediscoveryProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="BatteryHardwareProvider"/> class.
        /// </summary>
        public BatteryHardwareProvider()
            : this(null, new BatteryHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BatteryHardwareProvider"/> class.
        /// </summary>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        public BatteryHardwareProvider(SensorLifecycleOptions sensorLifecycleOptions)
            : this(null, new BatteryHardwareProviderOptions
            {
                SensorLifecycleOptions = sensorLifecycleOptions,
            })
        {
        }

        /// <summary>
        /// Initializes a battery provider with custom discovery and logging destinations.
        /// </summary>
        /// <param name="options">The provider options.</param>
        public BatteryHardwareProvider(BatteryHardwareProviderOptions options)
            : this(null, options)
        {
        }

        /// <summary>
        /// Initializes a battery provider with a replaceable enumeration boundary.
        /// </summary>
        /// <param name="deviceEnumerator">The alternate battery source, or <see langword="null"/> for system discovery.</param>
        /// <param name="options">The provider options.</param>
        internal BatteryHardwareProvider(
            IBatteryDeviceEnumerator deviceEnumerator,
            BatteryHardwareProviderOptions options)
        {
            _deviceEnumerator       = deviceEnumerator;
            var configuredOptions   = (options ?? throw new ArgumentNullException(nameof(options))).Clone();
            _sensorLifecycleOptions = configuredOptions.SensorLifecycleOptions;

            HardwareLog.ConfigureFilePath(configuredOptions.LogFilePath);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the battery device enumeration boundary associated with this instance.
        /// </summary>
        private readonly IBatteryDeviceEnumerator _deviceEnumerator;

        /// <summary>
        /// Stores the sensor lifecycle options state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleOptions _sensorLifecycleOptions;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<BatteryHardware> _hardwareChangeTracker = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<BatteryHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverBatteryHardware().Cast<IHardware>().ToArray();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> RediscoverHardware()
        {
            return DiscoverHardware();
        }

        /// <summary>
        /// Discovers battery hardware.
        /// </summary>
        /// <returns>The discover battery hardware entries.</returns>
        public IReadOnlyList<BatteryHardware> DiscoverBatteryHardware()
        {
            var result = DiscoverBatteryHardwareCore();
            var changes = _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<BatteryHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Merges Linux power supplies with raw HID++ devices.
        /// </summary>
        /// <param name="batteries">The discovered HID++ devices and destination for additional system batteries.</param>
        /// <param name="systemBatteries">The Linux power supplies discovered in the current scan.</param>
        internal static void MergeLinuxSystemBatteries(List<IBatteryDevice> batteries, IEnumerable<IBatteryDevice> systemBatteries)
        {
            // Each kernel HID++ entry can describe the same peripheral already opened through its raw HID interface.
            foreach (var systemBattery in systemBatteries)
            {
                var matchingBattery = Path.GetFileName(systemBattery.DevicePath).StartsWith("hidpp_battery_", StringComparison.Ordinal)
                    ? batteries.FirstOrDefault(battery => IsSameLogitechBattery(battery, systemBattery))
                    : null;

                if (matchingBattery == null)
                {
                    batteries.Add(systemBattery);
                }
                else if (!matchingBattery.ChargeLevel.HasValue
                      && systemBattery.TryReadStatus(out _)
                      && systemBattery.ChargeLevel.HasValue)
                {
                    // Keep a kernel-provided percentage when the direct device exposes only voltage or coarse levels.
                    batteries.Remove(matchingBattery);
                    matchingBattery.Dispose();

                    batteries.Add(systemBattery);
                }
                else
                {
                    systemBattery.Dispose();
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Discovers battery hardware core.
        /// </summary>
        /// <returns>The discover battery hardware core entries.</returns>
        private IReadOnlyList<BatteryHardware> DiscoverBatteryHardwareCore()
        {
            var result = new List<BatteryHardware>();

            var existingByID = _hardwareChangeTracker.Hardware.ToDictionary(
                item => item.ID,
                StringComparer.OrdinalIgnoreCase);

            IReadOnlyList<IBatteryDevice> devices;

            // Platform battery enumeration is optional; provider creation still yields an empty, usable collection when it fails.
            try
            {
                devices = (_deviceEnumerator == null ? EnumerateSystemBatteries() : _deviceEnumerator.GetDevices())
                       ?? Array.Empty<IBatteryDevice>();
            }
            catch (Exception ex)
            {
                HardwareLog.Logger.Log(LogLevel.Warn, nameof(BatteryHardwareProvider),
                    "Battery enumeration failed; the current discovery pass contains no devices.", ex);

                return result;
            }

            HardwareLog.Logger.Log(LogLevel.Debug, nameof(BatteryHardwareProvider),
                $"Battery enumeration returned {devices.Count} device(s).");

            // Reuse healthy battery instances where possible and replace only devices that need a fresh wrapper.
            foreach (var device in devices)
            {
                try
                {
                    var hardwareID = BatteryHardware.CreateHardwareID(device);

                    if (existingByID.TryGetValue(hardwareID, out var existing)
                     && !HardwareRefreshStatusUtilities.ShouldReplace(existing))
                    {
                        device.Dispose();
                        result.Add(existing);

                        HardwareLog.Logger.Log(LogLevel.Debug, nameof(BatteryHardwareProvider),
                            $"Reused battery hardware ID '{hardwareID}'.");

                        continue;
                    }

                    var hardware = new BatteryHardware(device, _sensorLifecycleOptions);

                    hardware.Refresh();

                    result.Add(hardware);

                    HardwareLog.Logger.Log(LogLevel.Info, nameof(BatteryHardwareProvider),
                        $"Battery hardware ID '{hardwareID}' was initialized with {hardware.Sensors.Count} sensor(s).");
                }
                catch (Exception ex)
                {
                    HardwareLog.Logger.Log(LogLevel.Warn, nameof(BatteryHardwareProvider), "A battery device could not be initialized.", ex);

                    device.Dispose();
                }
            }

            return result;
        }

        /// <summary>
        /// Enumerates the battery devices exposed by the current platform.
        /// </summary>
        /// <returns>The discovered battery devices.</returns>
        private static IReadOnlyList<IBatteryDevice> EnumerateSystemBatteries()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                var batteries = new List<IBatteryDevice>(WindowsBatteryDeviceEnumerator.GetSystemBatteries());

                try
                {
                    batteries.AddRange(LogitechHidBatteryDevice.Enumerate());
                }
                catch
                {
                    // An unavailable HID subsystem must not hide system batteries from the provider.
                }

                return batteries;
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                var batteries = new List<IBatteryDevice>();

                try
                {
                    batteries.AddRange(LogitechHidBatteryDevice.Enumerate());
                }
                catch
                {
                    // Keep sysfs batteries available if raw HID enumeration is unavailable.
                }

                MergeLinuxSystemBatteries(batteries, LinuxBatteryDeviceEnumerator.GetSystemBatteries());

                return batteries;
            }

            return Array.Empty<IBatteryDevice>();
        }

        /// <summary>
        /// Matches a kernel HID++ power supply to a device read directly through the protocol.
        /// </summary>
        /// <param name="first">The directly queried device.</param>
        /// <param name="second">The kernel power-supply device.</param>
        /// <returns><see langword="true"/> when both entries identify the same battery.</returns>
        private static bool IsSameLogitechBattery(IBatteryDevice first, IBatteryDevice second)
        {
            if (first is not LogitechHidBatteryDevice)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(first.SerialNumber)
             && !string.IsNullOrWhiteSpace(second.SerialNumber))
            {
                return StringComparer.OrdinalIgnoreCase.Equals(first.SerialNumber, second.SerialNumber);
            }

            return !string.IsNullOrWhiteSpace(first.Name)
                && StringComparer.OrdinalIgnoreCase.Equals(first.Name, second.Name);
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<BatteryHardware>> HardwareChanged;

        #endregion
    }
}
