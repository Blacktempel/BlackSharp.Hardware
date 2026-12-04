// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Utilities
{
    /// <summary>
    /// Provides reusable operations for device ID database.
    /// </summary>
    internal static class DeviceIDDatabaseUtilities
    {
        #region Internal

        /// <summary>
        /// Attempts to get vendor and device name.
        /// </summary>
        /// <typeparam name="TVendor">The vendor type.</typeparam>
        /// <typeparam name="TDevice">The device type.</typeparam>
        /// <param name="vendors">The vendors used by the operation.</param>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <param name="getVendorID">The get vendor identifier.</param>
        /// <param name="getVendorName">The get vendor name used by the operation.</param>
        /// <param name="getDevices">The get devices involved in the operation.</param>
        /// <param name="getDeviceID">The get device identifier.</param>
        /// <param name="getDeviceName">The get device name involved in the operation.</param>
        /// <param name="vendorName">When this method returns, contains the vendor name result.</param>
        /// <param name="deviceName">When this method returns, contains the device name result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryGetVendorAndDeviceName<TVendor, TDevice>(
            IReadOnlyList<TVendor> vendors,
            ushort vendorID,
            ushort deviceID,
            Func<TVendor, int> getVendorID,
            Func<TVendor, string> getVendorName,
            Func<TVendor, IReadOnlyList<TDevice>> getDevices,
            Func<TDevice, int> getDeviceID,
            Func<TDevice, string> getDeviceName,
            out string vendorName,
            out string deviceName)
        {
            vendorName = string.Empty;
            deviceName = string.Empty;

            // Locate the vendor first so callers can still display a useful manufacturer when the device ID is newer
            // than the bundled database.
            foreach (var vendor in vendors)
            {
                if (getVendorID(vendor) != vendorID)
                {
                    continue;
                }

                vendorName = getVendorName(vendor) ?? string.Empty;

                foreach (var device in getDevices(vendor))
                {
                    // Device IDs are unique only within their vendor table, which is why the nested lookup must not be
                    // flattened across all database entries.
                    if (getDeviceID(device) == deviceID)
                    {
                        deviceName = getDeviceName(device) ?? string.Empty;
                        break;
                    }
                }

                return !string.IsNullOrWhiteSpace(vendorName)
                    || !string.IsNullOrWhiteSpace(deviceName);
            }

            return false;
        }

        #endregion
    }
}
