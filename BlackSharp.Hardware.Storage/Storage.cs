// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Localization;
using BlackSharp.Hardware.Storage.Monitoring;
using BlackSharp.Hardware.Storage.StorageSpaces;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace BlackSharp.Hardware.Storage
{
    /// <summary>
    /// Provides process-wide storage discovery, refresh, monitoring and localization.
    /// </summary>
    public static class Storage
    {
        #region Fields

        /// <summary>
        /// Guards the resource culture and resource manager used by the facade.
        /// </summary>
        private static readonly object _resourceSyncRoot = new();

        /// <summary>
        /// Owns the process-wide disk topology and monitoring state.
        /// </summary>
        internal static readonly StorageRuntime DefaultRuntime = new(SystemStoragePlatform.Instance);

        /// <summary>
        /// Stores the culture used to resolve localized storage text.
        /// </summary>
        private static CultureInfo _resourceCulture;

        /// <summary>
        /// Stores the resource manager for localized storage text.
        /// </summary>
        private static ResourceManager _resourceManager;

        /// <summary>
        /// Stores the manifest base name of the localized storage resources.
        /// </summary>
        private static string _resourceBaseName;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the maximum number of consecutive refresh failures allowed before fully reprobing the device.
        /// </summary>
        /// <remarks>The default value is 3.</remarks>
        public static int MaxConsecutiveRefreshFailureCount { get; set; } = 3;

        /// <summary>
        /// Gets or sets whether USB storage devices are excluded from discovery, refreshes, wake-up and monitoring.
        /// </summary>
        /// <remarks>
        /// Disabled by default. Creating a <see cref="Provider.StorageHardwareProvider"/> initializes this process-wide
        /// setting from <see cref="Provider.StorageHardwareProviderOptions.ExcludeUsbDevices"/>.
        /// An active scan finishes with its captured setting; changing the value requests a new monitoring scan.
        /// While enabled, drive-letter and free-space mapping, mounted-volume usage and the Storage Spaces physical-drive
        /// fallback are omitted because those operations may open USB volumes or disks before their connection is known.
        /// </remarks>
        public static bool ExcludeUsbDevices
        {
            get => DefaultRuntime.ExcludeUsbDevices;
            set => DefaultRuntime.ExcludeUsbDevices = value;
        }

        /// <summary>
        /// Gets or sets the delay between removable-media polling cycles.<br/>
        /// Default is 1 second.
        /// </summary>
        /// <remarks>Setting a very low value may increase CPU usage, while setting a very high value may cause slower reaction to media changes.</remarks>
        public static TimeSpan MediaWatchLoopDelay
        {
            get => DefaultRuntime.MediaWatchLoopDelay;
            set => DefaultRuntime.MediaWatchLoopDelay = value;
        }

        /// <summary>
        /// Gets or sets how often monitored Windows disks have their partitions checked independently of SMART refreshes.
        /// Zero disables periodic checks; device notifications and explicit refreshes remain available.
        /// </summary>
        /// <remarks>The default interval is five minutes.</remarks>
        public static TimeSpan PartitionRefreshInterval
        {
            get => DefaultRuntime.PartitionRefreshInterval;
            set => DefaultRuntime.PartitionRefreshInterval = value;
        }

        /// <summary>
        /// Gets a snapshot of the currently cached storage devices.
        /// </summary>
        public static List<StorageDevice> CurrentDisks => DefaultRuntime.CurrentDisks;

        /// <summary>
        /// Gets or sets the culture used to localize assembly resources.
        /// </summary>
        /// <remarks>
        /// A <see langword="null"/> value uses the shared
        /// <see cref="HardwareLocalization.CurrentCulture"/> at access time.
        /// </remarks>
        public static CultureInfo ResourceCulture
        {
            get
            {
                lock (_resourceSyncRoot)
                {
                    return _resourceCulture ?? HardwareLocalization.CurrentCulture;
                }
            }
            set
            {
                lock (_resourceSyncRoot)
                {
                    _resourceCulture = value;
                }
            }
        }

        #endregion

        #region Public

        /// <summary>
        /// Gets the list of currently visible storage devices.
        /// </summary>
        /// <returns>A list of <see cref="StorageDevice"/> objects representing the currently visible storage devices.</returns>
        public static List<StorageDevice> GetDisks()
        {
            return DefaultRuntime.GetDisks();
        }

        /// <summary>
        /// Gets the currently visible disks using the supplied Windows kernel SMART fallback.
        /// </summary>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>The currently visible disks.</returns>
        public static List<StorageDevice> GetDisks(DriverDevice driver)
        {
            return DefaultRuntime.GetDisks(driver);
        }

        /// <summary>
        /// Reads concrete Microsoft Storage Spaces pools, their spaces and member references.
        /// Mounted-volume usage is read from the spaces' virtual disk interfaces.
        /// </summary>
        /// <param name="disks">Already detected disk objects used to resolve member references.</param>
        /// <returns>The non-primordial pools reported by Spaceport, or an empty list on other platforms.</returns>
        /// <remarks>USB member references and mounted-volume usage are omitted while <see cref="ExcludeUsbDevices"/> is enabled.</remarks>
        public static List<StoragePool> GetStoragePools(IReadOnlyList<StorageDevice> disks)
        {
            return DefaultRuntime.GetStoragePools(disks);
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
        public static bool TryGetStorageSpaceExtentDisks(StoragePool pool, StorageSpace space,
            out StorageSpaceExtentInfo extentInfo, int maximumResponseBytes = 128 * 1000 * 1000)
        {
            return DefaultRuntime.TryGetStorageSpaceExtentDisks(pool, space, out extentInfo, maximumResponseBytes);
        }

        /// <summary>
        /// Refreshes the current state of the specified storage device, including partitions when their configured interval has elapsed.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <returns>Whether the device state was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path and refresh only volatile disk data where possible.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        public static bool Refresh(StorageDevice device)
        {
            return DefaultRuntime.Refresh(device);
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
        public static bool Refresh(StorageDevice device, bool refreshSmartData)
        {
            return DefaultRuntime.Refresh(device, refreshSmartData);
        }

        /// <summary>
        /// Refreshes probe data and any due partitions using the supplied Windows kernel SMART fallback.
        /// </summary>
        /// <param name="device">The disk to refresh.</param>
        /// <param name="refreshSmartData">Whether to update the SMART attributes.</param>
        /// <param name="driver">The optional driver for Windows kernel SMART requests.</param>
        /// <returns>Whether the refresh changed the device snapshot.</returns>
        /// <exception cref="ArgumentNullException">The device is null.</exception>
        public static bool Refresh(StorageDevice device, bool refreshSmartData, DriverDevice driver)
        {
            return DefaultRuntime.Refresh(device, refreshSmartData, driver);
        }

        /// <summary>
        /// Refreshes volatile device telemetry for the specified storage device.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <returns>Whether the volatile data was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path and refresh only volatile disk data where possible.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        public static bool RefreshVolatileData(StorageDevice device)
        {
            return DefaultRuntime.RefreshVolatileData(device);
        }

        /// <summary>
        /// Refreshes the partitions of the specified storage device.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <returns>Whether the partitions were successfully refreshed or device had no changes.</returns>
        public static bool RefreshPartitions(StorageDevice device)
        {
            return DefaultRuntime.RefreshPartitions(device);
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
        public static bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions)
        {
            return DefaultRuntime.Refresh(device, refreshProbeData, refreshPartitions);
        }

        /// <summary>
        /// Refreshes the current state of the specified storage device.
        /// </summary>
        /// <param name="device">The device to refresh.</param>
        /// <param name="refreshProbeData">Whether to refresh the probe data.</param>
        /// <param name="refreshPartitions">Whether to refresh the partitions.</param>
        /// <param name="refreshSmartData">Whether to refresh SMART data as part of the probe data refresh. When disabled, previously collected SMART data is retained.</param>
        /// <returns>Whether the device state was successfully refreshed or device had no changes.</returns>
        /// <remarks>After the first full probe, compatible devices reuse their cached successful probe path and refresh only volatile disk data where possible.<br/>
        /// Polling HDD SMART data too frequently may cause performance degradation or audible clicking on some drives or USB/SATA bridges.<br/>
        /// Applications should throttle HDD refresh intervals appropriately.</remarks>
        public static bool Refresh(StorageDevice device, bool refreshProbeData, bool refreshPartitions, bool refreshSmartData)
        {
            return DefaultRuntime.Refresh(device, refreshProbeData, refreshPartitions, refreshSmartData);
        }

        /// <summary>
        /// Starts monitoring storage devices for changes.
        /// </summary>
        public static void StartMonitoring()
        {
            DefaultRuntime.StartMonitoring();
        }

        /// <summary>
        /// Stops explicit storage device monitoring when no event subscribers are registered.
        /// </summary>
        public static void StopMonitoring()
        {
            DefaultRuntime.StopMonitoring();
        }

        /// <summary>
        /// Refreshes the cached disks.
        /// </summary>
        public static void RefreshCachedDisks()
        {
            DefaultRuntime.RefreshCachedDisks();
        }

        /// <summary>
        /// Attempts to wake up the specified device if it is currently powered off.
        /// </summary>
        /// <param name="device">The storage device to wake up. Must not be null.</param>
        [ExcludeFromCodeCoverage]
        public static void TryWakeUp(StorageDevice device)
        {
            DefaultRuntime.TryWakeUp(device);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves text provider.
        /// </summary>
        /// <returns>The requested text provider.</returns>
        internal static ILocalizedTextProvider GetTextProvider()
        {
            lock (_resourceSyncRoot)
            {
                return GetTextProviderLocked(_resourceCulture ?? HardwareLocalization.CurrentCulture);
            }
        }

        /// <summary>
        /// Retrieves text provider.
        /// </summary>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested text provider.</returns>
        internal static ILocalizedTextProvider GetTextProvider(CultureInfo culture)
        {
            lock (_resourceSyncRoot)
            {
                return GetTextProviderLocked(culture ?? CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Resolves resource base name.
        /// </summary>
        /// <param name="assembly">The assembly used by the operation.</param>
        /// <returns>The resolved resource base name value.</returns>
        internal static string ResolveResourceBaseName(Assembly assembly)
        {
            if (assembly == null)
            {
                return string.Empty;
            }

            var resourceNames = assembly.GetManifestResourceNames();

            if (resourceNames == null || resourceNames.Length == 0)
            {
                return string.Empty;
            }

            const string preferredSuffix   = ".Resources.Resources.resources";
            const string fallbackSuffix    = ".Resources.resources";
            const string resourceExtension = ".resources";

            // Prefer the conventional nested Resources/Resources manifest name used by this
            // assembly before accepting the broader satellite-resource suffix.
            foreach (var resourceName in resourceNames)
            {
                if (resourceName != null && resourceName.EndsWith(preferredSuffix, StringComparison.Ordinal))
                {
                    return resourceName.Substring(0, resourceName.Length - resourceExtension.Length);
                }
            }

            // Check each manifest name for the alternate resource suffix.
            foreach (var resourceName in resourceNames)
            {
                if (resourceName != null && resourceName.EndsWith(fallbackSuffix, StringComparison.Ordinal))
                {
                    return resourceName.Substring(0, resourceName.Length - resourceExtension.Length);
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Determines whether the configured partition refresh interval has elapsed for a disk.
        /// </summary>
        /// <param name="device">The disk being refreshed.</param>
        /// <returns>Whether another partition read is due.</returns>
        internal static bool IsPartitionRefreshDue(StorageDevice device)
        {
            return DefaultRuntime.IsPartitionRefreshDue(device);
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves text provider locked.
        /// </summary>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested text provider locked.</returns>
        private static ILocalizedTextProvider GetTextProviderLocked(CultureInfo culture)
        {
            if (_resourceManager == null)
            {
                _resourceBaseName = ResolveResourceBaseName(typeof(Storage).Assembly);

                if (!string.IsNullOrWhiteSpace(_resourceBaseName))
                {
                    _resourceManager = new ResourceManager(_resourceBaseName, typeof(Storage).Assembly);
                }
            }

            return _resourceManager != null
                 ? new ResourceManagerLocalizedTextProvider(_resourceManager, culture)
                 : null;
        }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when the set of available storage devices changes.
        /// </summary>
        /// <remarks>Subscribe to this event to be notified when storage devices are added or removed.<br/>
        /// The event provides information about the change through the <see cref="StorageDevicesChangedEventArgs"/> parameter.</remarks>
        public static event EventHandler<StorageDevicesChangedEventArgs> DevicesChanged
        {
            add    => DefaultRuntime.DevicesChanged += value;
            remove => DefaultRuntime.DevicesChanged -= value;
        }

        #endregion
    }
}
