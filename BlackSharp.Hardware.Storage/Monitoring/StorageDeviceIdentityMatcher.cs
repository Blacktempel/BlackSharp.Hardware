// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Devices;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Provides the storage device identity matcher implementation used by the hardware monitoring system.
    /// </summary>
    internal static class StorageDeviceIdentityMatcher
    {
        #region Public

        /// <summary>
        /// Processes find best match for the storage device identity matcher component.
        /// </summary>
        /// <param name="candidates">The candidates used by the operation.</param>
        /// <param name="reference">The reference used by the operation.</param>
        /// <returns>The value produced by find best match.</returns>
        public static StorageDevice FindBestMatch(IEnumerable<StorageDevice> candidates, StorageDevice reference)
        {
            if (candidates == null || reference == null)
            {
                return null;
            }

            // Prefer the strongest normalized identity available. It survives path changes better than the individual
            // fallback comparisons below.
            var stableKey = GetStableKey(reference);

            if (!string.IsNullOrWhiteSpace(stableKey))
            {
                foreach (var candidate in candidates)
                {
                    if (string.Equals(stableKey, GetStableKey(candidate), StringComparison.OrdinalIgnoreCase))
                    {
                        return candidate;
                    }
                }
            }

            // A partially refreshed candidate may not yet produce the same composite key. Retry progressively weaker
            // identities in an order that minimizes accidental matches after hotplug.
            foreach (var candidate in candidates)
            {
                if (!string.IsNullOrWhiteSpace(reference.DeviceInstanceID)
                 && string.Equals(reference.DeviceInstanceID, candidate.DeviceInstanceID, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            // Paths are less stable than instance IDs but remain reliable within one enumeration cycle.
            foreach (var candidate in candidates)
            {
                if (!string.IsNullOrWhiteSpace(reference.DevicePath)
                 && string.Equals(reference.DevicePath, candidate.DevicePath, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }

                if (!string.IsNullOrWhiteSpace(reference.AlternateDevicePath)
                 && string.Equals(reference.AlternateDevicePath, candidate.AlternateDevicePath, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            // Serial numbers can be duplicated by bridges, so require the product name as a final disambiguator.
            foreach (var candidate in candidates)
            {
                if (!string.IsNullOrWhiteSpace(reference.SerialNumber)
                 && string.Equals(reference.SerialNumber, candidate.SerialNumber, StringComparison.OrdinalIgnoreCase)
                 && string.Equals(reference.ProductName ?? string.Empty, candidate.ProductName ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// Retrieves stable key.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested stable key.</returns>
        public static string GetStableKey(StorageDevice device)
        {
            if (device == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(device.DeviceInstanceID))
            {
                // Device-instance identity is preferred because it includes the operating-system topology and normally
                // distinguishes identical drives attached through different ports.
                return "INSTANCE:" + StringUtilities.TrimNullPadding(device.DeviceInstanceID).ToUpperInvariant();
            }

            if (device.StorageDeviceNumber.HasValue)
            {
                return "DISK:" + device.StorageDeviceNumber.Value.ToString(CultureInfo.InvariantCulture);
            }

            if (!string.IsNullOrWhiteSpace(device.SerialNumber))
            {
                // Pair firmware serials with the product name to reduce collisions caused by generic USB bridges.
                return "SERIAL:" + StringUtilities.TrimNullPadding(device.SerialNumber).ToUpperInvariant() + "|" + StringUtilities.TrimNullPadding(device.ProductName ?? string.Empty).ToUpperInvariant();
            }

            if (!string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return "PATH:" + StringUtilities.TrimNullPadding(device.DevicePath).ToUpperInvariant();
            }

            if (!string.IsNullOrWhiteSpace(device.AlternateDevicePath))
            {
                return "ALT:" + StringUtilities.TrimNullPadding(device.AlternateDevicePath).ToUpperInvariant();
            }

            return string.Empty;
        }

        #endregion
    }
}
