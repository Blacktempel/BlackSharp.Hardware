// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Utilities;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.Storage.Usb
{
    /// <summary>
    /// Reads USBID data from the underlying device or platform.
    /// </summary>
    internal static class USBIDReader
    {
        #region Constructor

        /// <summary>
        /// Initializes static state for the <see cref="USBIDReader"/> type.
        /// </summary>
        static USBIDReader()
        {
            ReadUSBIDs();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed USBID file name value used by this component.
        /// </summary>
        const string USBIDFileName = "usb.ids.gz";

        /// <summary>
        /// Stores the shared regex state used across component instances.
        /// </summary>
        static Regex _regex             = new Regex(@"^([0-9A-Fa-f]+|\d+)\s\s(.+)$");
        static List<UsbVendor> _vendors = new List<UsbVendor>();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the vendors associated with this instance.
        /// </summary>
        public static IReadOnlyList<UsbVendor> Vendors => _vendors;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to get vendor and device name.
        /// </summary>
        /// <param name="vendorID">The vendor ID used by the operation.</param>
        /// <param name="productID">The product ID used by the operation.</param>
        /// <param name="vendorName">When this method returns, contains the vendor name result.</param>
        /// <param name="deviceName">When this method returns, contains the device name result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetVendorAndDeviceName(ushort vendorID, ushort productID, out string vendorName, out string deviceName)
        {
            return DeviceIDDatabaseUtilities.TryGetVendorAndDeviceName(
                _vendors,
                vendorID,
                productID,
                vendor => vendor.ID,
                vendor => vendor.Name,
                vendor => vendor.Devices,
                device => device.ID,
                device => device.Name,
                out vendorName,
                out deviceName);
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads USBI ds from the underlying device or platform.
        /// </summary>
        private static void ReadUSBIDs()
        {
            var resourceName =
                $"{typeof(USBIDReader).Assembly.GetName().Name}.Resources.{USBIDFileName}";

            using (var stream = ResourceExtractor.GetResourceFileGZipStream(resourceName))
            {
                // Parse the usb.ids hierarchy by indentation so product IDs remain associated with their current vendor.
                if (stream == null)
                {
                    return;
                }

                using (var reader = new StreamReader(stream))
                {
                    string    rawLine;
                    UsbVendor vendor = null;
                    UsbDevice device = null;

                    // Parse each data line while maintaining the current vendor and product hierarchy.
                    while ((rawLine = reader.ReadLine()) != null)
                    {
                        if (rawLine.StartsWith("#", StringComparison.Ordinal) || rawLine.Length == 0)
                        {
                            continue;
                        }

                        var lineValues = GetLineValues(rawLine.Trim());

                        if (lineValues == null)
                        {
                            continue;
                        }

                        if (rawLine.StartsWith("\t\t", StringComparison.Ordinal))
                        {
                            if (device != null)
                            {
                                device.Interfaces.Add(new UsbInterface(lineValues.Item1, lineValues.Item2));
                            }
                        }
                        else if (rawLine.StartsWith("\t", StringComparison.Ordinal))
                        {
                            if (vendor != null)
                            {
                                device = new UsbDevice(lineValues.Item1, lineValues.Item2);

                                vendor.Devices.Add(device);
                            }
                        }
                        else
                        {
                            vendor = new UsbVendor(lineValues.Item1, lineValues.Item2);

                            _vendors.Add(vendor);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Retrieves line values.
        /// </summary>
        /// <param name="line">The line used by the operation.</param>
        /// <returns>The requested line values.</returns>
        private static Tuple<int, string> GetLineValues(string line)
        {
            var match = _regex.Match(line);

            if (match.Success)
            {
                int.TryParse(match.Groups[1].Value, NumberStyles.HexNumber, null, out var value);

                return Tuple.Create(value, match.Groups[2].Value);
            }

            return null;
        }

        #endregion
    }
}
