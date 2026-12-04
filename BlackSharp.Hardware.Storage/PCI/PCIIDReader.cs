// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Utilities;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.Storage.PCI
{
    /// <summary>
    /// Reads PCIID data from the underlying device or platform.
    /// </summary>
    internal static class PCIIDReader
    {
        #region Constructor

        /// <summary>
        /// Initializes static state for the <see cref="PCIIDReader"/> type.
        /// </summary>
        static PCIIDReader()
        {
            ReadPCIIDs();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed PCIID file name value used by this component.
        /// </summary>
        const string PCIIDFileName = "pci.ids.gz";

        /// <summary>
        /// Stores the shared regex normal state used across component instances.
        /// </summary>
        static Regex _regexNormal       = new Regex(@"^([0-9A-Fa-f]+|\d+)\s\s(.+)$");

        /// <summary>
        /// Stores the shared regex sub state used across component instances.
        /// </summary>
        static Regex _regexSub          = new Regex(@"^([0-9A-Fa-f]+|\d+)\s([0-9A-Fa-f]+|\d+)\s\s(.+)$");
        static List<PCIVendor> _vendors = new List<PCIVendor>();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the vendors associated with this instance.
        /// </summary>
        public static IReadOnlyList<PCIVendor> Vendors => _vendors;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to get vendor and device name.
        /// </summary>
        /// <param name="vendorID">The vendor ID used by the operation.</param>
        /// <param name="deviceID">The device ID involved in the operation.</param>
        /// <param name="vendorName">When this method returns, contains the vendor name result.</param>
        /// <param name="deviceName">When this method returns, contains the device name result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetVendorAndDeviceName(ushort vendorID, ushort deviceID, out string vendorName, out string deviceName)
        {
            return DeviceIDDatabaseUtilities.TryGetVendorAndDeviceName(
                _vendors,
                vendorID,
                deviceID,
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
        /// Reads PCII ds from the underlying device or platform.
        /// </summary>
        private static void ReadPCIIDs()
        {
            var resourceName =
                $"{typeof(PCIIDReader).Assembly.GetName().Name}.Resources.{PCIIDFileName}";

            using (var stream = ResourceExtractor.GetResourceFileGZipStream(resourceName))
            {
                // Parse the pci.ids hierarchy by indentation: vendor lines own the following device and subsystem lines.
                if (stream == null)
                {
                    return;
                }

                using (var reader = new StreamReader(stream))
                {
                    string    rawLine;
                    PCIVendor vendor = null;
                    PCIDevice device = null;

                    // Parse each data line while maintaining the current vendor and device hierarchy.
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
                                device.SubDevices.Add(new PCISubDevice(lineValues.Item1, lineValues.Item2, lineValues.Item3));
                            }
                        }
                        else if (rawLine.StartsWith("\t", StringComparison.Ordinal))
                        {
                            if (vendor != null)
                            {
                                device = new PCIDevice(lineValues.Item1, lineValues.Item3);

                                vendor.Devices.Add(device);
                            }
                        }
                        else
                        {
                            vendor = new PCIVendor(lineValues.Item1, lineValues.Item3);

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
        private static Tuple<int, int, string> GetLineValues(string line)
        {
            var match = _regexNormal.Match(line);

            if (match.Success)
            {
                int.TryParse(match.Groups[1].Value, NumberStyles.HexNumber, null, out var vendor);

                return Tuple.Create(vendor, -1, match.Groups[2].Value);
            }

            match = _regexSub.Match(line);

            if (match.Success)
            {
                int.TryParse(match.Groups[1].Value, NumberStyles.HexNumber, null, out var vendor);
                int.TryParse(match.Groups[2].Value, NumberStyles.HexNumber, null, out var device);

                return Tuple.Create(vendor, device, match.Groups[3].Value);
            }

            return null;
        }

        #endregion
    }
}
