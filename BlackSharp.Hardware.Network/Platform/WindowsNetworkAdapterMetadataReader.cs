// SPDX-License-Identifier: MPL-2.0

#if !NETSTANDARD2_0
using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Extensions;
using Microsoft.Win32;
using System.Globalization;
#endif
using BlackSharp.Hardware.Network.Models;
using System.Text.RegularExpressions;

#pragma warning disable CA1416 // This call site is reachable on all platforms.

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Reads Windows network-adapter metadata from the registry and operating-system APIs.
    /// </summary>
    internal static class WindowsNetworkAdapterMetadataReader
    {
        #region Fields

        /// <summary>
        /// Defines the fixed network adapter class path value used by this component.
        /// </summary>
        private const string NetworkAdapterClassPath =
            @"SYSTEM\CurrentControlSet\Control\Class\{4D36E972-E325-11CE-BFC1-08002BE10318}";

        /// <summary>
        /// Stores the shared hardware ID pattern state used across component instances.
        /// </summary>
        private static readonly Regex HardwareIDPattern = new(
            @"VEN_(?<vendor>[0-9A-F]{4}).*DEV_(?<device>[0-9A-F]{4})",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared link speed pattern state used across component instances.
        /// </summary>
        private static readonly Regex LinkSpeedPattern = new(
            @"(?<value>\d+(?:[\.,]\d+)?)\s*(?<unit>[KMG])(?:BPS|BIT)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        #endregion

        #region Public

        /// <summary>
        /// Adds Windows WLAN state and registry metadata to the interface snapshot.
        /// </summary>
        /// <param name="snapshot">The snapshot to enrich.</param>
        public static void Enrich(NetworkInterfaceSnapshot snapshot)
        {
            // Wireless state comes from WLAN APIs; desktop targets then enrich the same snapshot
            // with registry-backed driver and adapter metadata.
            WindowsWirelessMetadataReader.Enrich(snapshot);

#if !NETSTANDARD2_0
            using var hive = new WindowsNetworkRegistryKey(RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default));

            EnrichFromRegistry(snapshot, hive, NetworkAdapterClassPath);
#endif
        }

        #endregion

#if !NETSTANDARD2_0

        #region Internal

        /// <summary>
        /// Reads device metadata from the registry entry matching the snapshot's interface ID.
        /// </summary>
        /// <param name="snapshot">The snapshot to enrich.</param>
        /// <param name="hive">The registry root containing the adapter class.</param>
        /// <param name="classPath">The adapter class path relative to the root.</param>
        internal static void EnrichFromRegistry(NetworkInterfaceSnapshot snapshot, IWindowsNetworkRegistryKey hive, string classPath)
        {
            using var adapterKey = FindAdapterKey(hive, classPath, snapshot.ID);

            if (adapterKey == null)
            {
                return;
            }

            snapshot.Manufacturer = StringExtensions.FirstNotNullOrWhiteSpace(
                ReadString(adapterKey, "ProviderName"),
                ReadString(adapterKey, "Manufacturer"),
                snapshot.Manufacturer);

            snapshot.Model = StringExtensions.FirstNotNullOrWhiteSpace(
                ReadString(adapterKey, "DriverDesc"),
                snapshot.Model,
                snapshot.Description);

            snapshot.DriverName = StringExtensions.FirstNotNullOrWhiteSpace(
                ReadString(adapterKey, "DriverName"),
                ReadString(adapterKey, "ComponentId"),
                snapshot.DriverName);

            snapshot.DriverVersion = StringExtensions.FirstNotNullOrWhiteSpace(ReadString(adapterKey, "DriverVersion"), snapshot.DriverVersion);
            snapshot.DriverDate    = StringExtensions.FirstNotNullOrWhiteSpace(ReadString(adapterKey, "DriverDate"   ), snapshot.DriverDate);

            snapshot.PnPDeviceID = StringExtensions.FirstNotNullOrWhiteSpace(
                ReadString(adapterKey, "MatchingDeviceId"),
                ReadString(adapterKey, "ComponentId"),
                snapshot.PnPDeviceID);

            snapshot.IsHiddenOrFilterInterface =
                snapshot.IsHiddenOrFilterInterface
             || NetworkInterfaceClassifier.IsHiddenOrFilter(snapshot, ReadInteger(adapterKey, "Characteristics"));

            ApplyHardwareIdentifiers(snapshot);

            snapshot.ReceiveBufferSize  = ReadInteger(adapterKey, "*ReceiveBuffers" , "ReceiveBuffers" , "RxBuffers");
            snapshot.TransmitBufferSize = ReadInteger(adapterKey, "*TransmitBuffers", "TransmitBuffers", "TxBuffers");

            if (snapshot.ReceiveBufferSize.HasValue || snapshot.TransmitBufferSize.HasValue)
            {
                snapshot.BufferSizeUnit = NetworkBufferSizeUnit.Descriptors;
            }

            snapshot.MaximumLinkSpeedBitsPerSecond ??= ReadMaximumLinkSpeed(adapterKey);
        }

        #endregion

        #region Private

        /// <summary>
        /// Opens the entry for an interface in the adapter class.
        /// </summary>
        /// <param name="hive">The registry root containing the adapter class.</param>
        /// <param name="classPath">The adapter class path relative to the root.</param>
        /// <param name="interfaceID">The interface identifier.</param>
        /// <returns>The open adapter entry, or null when the adapter is absent.</returns>
        private static IWindowsNetworkRegistryKey FindAdapterKey(IWindowsNetworkRegistryKey hive, string classPath, string interfaceID)
        {
            if (string.IsNullOrWhiteSpace(interfaceID))
            {
                return null;
            }

            IWindowsNetworkRegistryKey classKey = null;

            try
            {
                classKey = hive.OpenSubKey(classPath);

                if (classKey == null)
                {
                    return null;
                }

                // Inspect every network-class registry entry until its interface identity matches the adapter.
                foreach (var subKeyName in classKey.GetSubKeyNames())
                {
                    IWindowsNetworkRegistryKey candidate = null;

                    try
                    {
                        candidate = classKey.OpenSubKey(subKeyName);

                        var instanceID = ReadString(candidate, "NetCfgInstanceId");

                        if (StringComparer.OrdinalIgnoreCase.Equals(instanceID, interfaceID))
                        {
                            return candidate;
                        }
                    }
                    catch
                    {
                        // Continue with the remaining adapter registry entries.
                    }

                    candidate?.Dispose();
                }

                return null;
            }
            catch
            {
                return null;
            }
            finally
            {
                classKey?.Dispose();
            }
        }

        /// <summary>
        /// Applies hardware identifiers.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ApplyHardwareIdentifiers(NetworkInterfaceSnapshot snapshot)
        {
            var match = HardwareIDPattern.Match(snapshot.PnPDeviceID ?? string.Empty);

            if (!match.Success)
            {
                return;
            }

            snapshot.VendorID = NetworkVendorResolver.NormalizeIdentifier(match.Groups["vendor"].Value);
            snapshot.DeviceID = NetworkVendorResolver.NormalizeIdentifier(match.Groups["device"].Value);
        }

        /// <summary>
        /// Reads maximum link speed from the underlying device or platform.
        /// </summary>
        /// <param name="adapterKey">The adapter key used by the operation.</param>
        /// <returns>The maximum link speed value read from the underlying device or platform.</returns>
        private static long? ReadMaximumLinkSpeed(IWindowsNetworkRegistryKey adapterKey)
        {
            string[] paths =
            {
                @"Ndi\params\*SpeedDuplex\enum",
                @"Ndi\params\SpeedDuplex\enum",
            };

            long? maximum = null;

            // Try every supported registry location for the adapter's maximum link speed.
            foreach (var path in paths)
            {
                try
                {
                    using var valuesKey = adapterKey.OpenSubKey(path);

                    if (valuesKey == null)
                    {
                        continue;
                    }

                    // Parse each supported speed setting and retain the highest declared value.
                    foreach (var valueName in valuesKey.GetValueNames())
                    {
                        var speed = ParseLinkSpeed(valuesKey.GetValue(valueName)?.ToString());

                        if (speed.HasValue && (!maximum.HasValue || speed.Value > maximum.Value))
                        {
                            maximum = speed;
                        }
                    }
                }
                catch
                {
                    // Driver capability metadata is optional and vendor-specific.
                }
            }

            return maximum;
        }

        /// <summary>
        /// Parses link speed.
        /// </summary>
        /// <param name="value">The value to use for parse link speed.</param>
        /// <returns>The parsed link speed value.</returns>
        private static long? ParseLinkSpeed(string value)
        {
            // Driver metadata is localized inconsistently, so accept either decimal separator before unit parsing.
            var match = LinkSpeedPattern.Match(value ?? string.Empty);

            if (!match.Success
             || !decimal.TryParse(
                    match.Groups["value"].Value.Replace(',', '.'),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var numericValue))
            {
                return null;
            }

            DataUnit? sourceUnit = match.Groups["unit"].Value.ToUpperInvariant() switch
            {
                "G" => DataUnit.GigaBit,
                "M" => DataUnit.MegaBit,
                "K" => DataUnit.KiloBit,
                _   => null,
            };

            if (!sourceUnit.HasValue)
            {
                return null;
            }

            // Normalize all accepted K/M/G forms to the model's integral bits-per-second representation.
            var bitsPerSecond = DataUnitConverter.ToBit(numericValue, sourceUnit.Value);

            return bitsPerSecond > 0 && bitsPerSecond <= long.MaxValue
                 ? decimal.ToInt64(decimal.Round(bitsPerSecond))
                 : null;
        }

        /// <summary>
        /// Reads integer from the underlying device or platform.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="names">The names used by the operation.</param>
        /// <returns>The integer value read from the underlying device or platform.</returns>
        private static long? ReadInteger(IWindowsNetworkRegistryKey key, params string[] names)
        {
            // Return the first registry value name that can be converted into an integer.
            foreach (var name in names)
            {
                try
                {
                    var value = key.GetValue(name);

                    if (value == null)
                    {
                        continue;
                    }

                    if (value is int integer && integer >= 0)
                    {
                        return integer;
                    }

                    if (value is long longInteger && longInteger >= 0)
                    {
                        return longInteger;
                    }

                    if (long.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                     && parsed >= 0)
                    {
                        return parsed;
                    }
                }
                catch
                {
                    // Continue with vendor aliases.
                }
            }

            return null;
        }

        /// <summary>
        /// Reads string from the underlying device or platform.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The string value read from the underlying device or platform.</returns>
        private static string ReadString(IWindowsNetworkRegistryKey key, string name)
        {
            try
            {
                var value = key?.GetValue(name);

                return value?.ToString()?.Trim() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        #endregion
#endif
    }
}

#pragma warning restore CA1416
