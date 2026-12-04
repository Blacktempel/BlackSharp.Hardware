// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Network.Models;
using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Reads Linux adapter identifiers, wireless signal statistics and association data.
    /// </summary>
    internal sealed class LinuxNetworkAdapterMetadataReader
    {
        #region Constructor

        /// <summary>
        /// Initializes an adapter metadata reader against the specified Linux data sources.
        /// </summary>
        /// <param name="interfaceRoot">The directory containing Linux network interfaces.</param>
        /// <param name="wirelessStatisticsPath">The wireless statistics table path.</param>
        /// <param name="linkReader">The source of wireless association data.</param>
        internal LinuxNetworkAdapterMetadataReader(string interfaceRoot, string wirelessStatisticsPath, ILinuxWirelessLinkReader linkReader)
        {
            _interfaceRoot          = interfaceRoot;
            _wirelessStatisticsPath = wirelessStatisticsPath;
            _linkReader             = linkReader;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Minimum delay between link queries for the same wireless interface.
        /// </summary>
        private const double WirelessLinkCacheSeconds = 2;

        /// <summary>
        /// Synchronizes cached wireless snapshots and their kernel queries.
        /// </summary>
        private readonly object                                    _wirelessLinkSyncRoot   = new();

        /// <summary>
        /// Stores the most recent link snapshot for each wireless interface.
        /// </summary>
        private readonly Dictionary<string, LinuxWirelessLinkInfo> _wirelessLinkCache      = new(StringComparer.Ordinal);

        /// <summary>
        /// Stores the sysfs network class directory.
        /// </summary>
        private readonly string                                    _interfaceRoot;

        /// <summary>
        /// Stores the path to the procfs wireless statistics table.
        /// </summary>
        private readonly string                                    _wirelessStatisticsPath;

        /// <summary>
        /// Reads association data for the interface.
        /// </summary>
        private readonly ILinuxWirelessLinkReader                  _linkReader;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the reader for system-wide network interfaces and wireless statistics.
        /// </summary>
        internal static LinuxNetworkAdapterMetadataReader Instance { get; } = new(
            "/sys/class/net",
            "/proc/net/wireless",
            LinuxNl80211Client.Instance);

        #endregion

        #region Public

        /// <summary>
        /// Adds Linux device identifiers and wireless association metadata to the adapter snapshot.
        /// </summary>
        /// <param name="snapshot">The adapter snapshot to enrich.</param>
        public void Enrich(NetworkInterfaceSnapshot snapshot)
        {
            if (snapshot == null || !IsSafeInterfaceName(snapshot.Name))
            {
                return;
            }

            var interfacePath = Path.Combine(_interfaceRoot, snapshot.Name);

            ReadDeviceMetadata(snapshot, Path.Combine(interfacePath, "device"));

            if (IsWirelessInterface(snapshot.Name))
            {
                var wireless = ReadWirelessLink(snapshot.Name);

                snapshot.InterfaceType                  = NetworkInterfaceType.Wireless80211;
                snapshot.WirelessNetworkName            = wireless.NetworkName;
                snapshot.WirelessSignalQualityPercent   = wireless.SignalQualityPercent;
                snapshot.ReceiveLinkSpeedBitsPerSecond  = wireless.ReceiveRateBitsPerSecond  ?? snapshot.ReceiveLinkSpeedBitsPerSecond;
                snapshot.TransmitLinkSpeedBitsPerSecond = wireless.TransmitRateBitsPerSecond ?? snapshot.TransmitLinkSpeedBitsPerSecond;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Adds identification data from a Linux interface's device directory to the snapshot.
        /// </summary>
        /// <param name="snapshot">The interface snapshot to populate.</param>
        /// <param name="devicePath">The path containing PCI IDs and device properties.</param>
        internal static void ReadDeviceMetadata(NetworkInterfaceSnapshot snapshot, string devicePath)
        {
            snapshot.VendorID = NetworkVendorResolver.NormalizeIdentifier(FileUtilities.ReadAllTextOrEmpty(Path.Combine(devicePath, "vendor")));
            snapshot.DeviceID = NetworkVendorResolver.NormalizeIdentifier(FileUtilities.ReadAllTextOrEmpty(Path.Combine(devicePath, "device")));

            snapshot.SubsystemVendorID = NetworkVendorResolver.NormalizeIdentifier(FileUtilities.ReadAllTextOrEmpty(Path.Combine(devicePath, "subsystem_vendor")));
            snapshot.SubsystemDeviceID = NetworkVendorResolver.NormalizeIdentifier(FileUtilities.ReadAllTextOrEmpty(Path.Combine(devicePath, "subsystem_device")));

            var deviceProperties = ReadProperties(Path.Combine(devicePath, "uevent"));

            snapshot.DriverName   = GetValue(deviceProperties, "DRIVER"       );
            snapshot.BusAddress   = GetValue(deviceProperties, "PCI_SLOT_NAME");
            snapshot.PnPDeviceID  = GetValue(deviceProperties, "MODALIAS"     );
            snapshot.Manufacturer = NetworkVendorResolver.Resolve(snapshot.VendorID);
        }

        /// <summary>
        /// Reads currently negotiated wireless telemetry.
        /// </summary>
        /// <param name="interfaceName">The Linux network interface name.</param>
        /// <returns>The available wireless connection details.</returns>
        internal LinuxWirelessLinkInfo ReadWirelessLink(string interfaceName)
        {
            if (!IsSafeInterfaceName(interfaceName))
            {
                return new LinuxWirelessLinkInfo();
            }

            lock (_wirelessLinkSyncRoot)
            {
                var now = Stopwatch.GetTimestamp();

                if (_wirelessLinkCache.TryGetValue(interfaceName, out var cached)
                 && (now - cached.SampleTimestamp) / (double)Stopwatch.Frequency < WirelessLinkCacheSeconds)
                {
                    return cached;
                }

                var result = ReadWirelessLinkCore(interfaceName);

                result.SampleTimestamp = Stopwatch.GetTimestamp();
                _wirelessLinkCache[interfaceName] = result;

                return result;
            }
        }

        /// <summary>
        /// Queries the current wireless link from kernel statistics and nl80211.
        /// </summary>
        /// <param name="interfaceName">The Linux network interface name.</param>
        /// <returns>The uncached wireless connection details.</returns>
        internal LinuxWirelessLinkInfo ReadWirelessLinkCore(string interfaceName)
        {
            var result = new LinuxWirelessLinkInfo
            {
                SignalQualityPercent = ReadWirelessSignalQuality(interfaceName),
            };

            try
            {
                _linkReader.ReadWirelessLink(interfaceName, result);
            }
            catch
            {
                // An unavailable nl80211 interface or disappearing Wi-Fi device must not interrupt monitoring.
            }

            return result;
        }

        /// <summary>
        /// Determines whether safe interface name.
        /// </summary>
        /// <param name="value">The value to use for is safe interface name.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsSafeInterfaceName(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.IndexOf(Path.DirectorySeparatorChar) < 0
                && value.IndexOf(Path.AltDirectorySeparatorChar) < 0
                && value != "."
                && value != ".."
                && value.All(character => char.IsLetterOrDigit(character)
                    || character == '_' || character == '-' || character == '.' || character == ':');
        }

        /// <summary>
        /// Reads properties from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The properties entries read from the underlying device or platform.</returns>
        internal static IReadOnlyDictionary<string, string> ReadProperties(string path)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                if (!File.Exists(path))
                {
                    return result;
                }

                // Parse every key-value assignment exposed by the Linux interface metadata file.
                foreach (var line in File.ReadAllLines(path))
                {
                    var separator = line.IndexOf('=');

                    if (separator <= 0)
                    {
                        continue;
                    }

                    result[line.Substring(0, separator)] = line.Substring(separator + 1).Trim();
                }
            }
            catch
            {
                // Return the metadata read before an interface disappeared.
            }

            return result;
        }

        /// <summary>
        /// Retrieves value.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested value.</returns>
        internal static string GetValue(IReadOnlyDictionary<string, string> values, string name)
        {
            return values.TryGetValue(name, out var value) ? value : string.Empty;
        }

        /// <summary>
        /// Reads wireless signal quality from the underlying device or platform.
        /// </summary>
        /// <param name="interfaceName">The interface name used by the operation.</param>
        /// <returns>The wireless signal quality value read from the underlying device or platform.</returns>
        internal double? ReadWirelessSignalQuality(string interfaceName)
        {
            try
            {
                if (!File.Exists(_wirelessStatisticsPath))
                {
                    return null;
                }

                return ParseWirelessSignalQuality(File.ReadAllLines(_wirelessStatisticsPath), interfaceName);
            }
            catch
            {
                // Wireless telemetry is optional.
            }

            return null;
        }

        /// <summary>
        /// Parses the signal quality for one interface from Linux wireless statistics.
        /// </summary>
        /// <param name="lines">The lines of the wireless statistics table.</param>
        /// <param name="interfaceName">The interface whose link quality is requested.</param>
        /// <returns>The normalized quality percentage, or no value for missing or malformed data.</returns>
        internal static double? ParseWirelessSignalQuality(IEnumerable<string> lines, string interfaceName)
        {
            // Find the requested interface before reading its link quality column.
            foreach (var line in lines)
            {
                var separator = line.IndexOf(':');

                if (separator < 0
                 || !StringComparer.Ordinal.Equals(line.Substring(0, separator).Trim(), interfaceName))
                {
                    continue;
                }

                var values = line.Substring(separator + 1)
                    .Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

                if (values.Length < 2
                 || !double.TryParse(
                        values[1].TrimEnd('.'),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out var linkQuality))
                {
                    return null;
                }

                return MathEx.Clamp(linkQuality / 70.0 * 100.0, 0.0, 100.0);
            }

            return null;
        }

        /// <summary>
        /// Determines whether an interface has a Linux wireless PHY or legacy wireless statistics.
        /// </summary>
        /// <param name="interfaceName">The Linux network interface name.</param>
        /// <returns><see langword="true"/> when wireless metadata is present.</returns>
        internal bool IsWirelessInterface(string interfaceName)
        {
            var path = Path.Combine(_interfaceRoot, interfaceName);

            return Directory.Exists(Path.Combine(path, "phy80211"))
                || Directory.Exists(Path.Combine(path, "wireless"))
                || ReadWirelessSignalQuality(interfaceName).HasValue;
        }

        #endregion
    }
}
