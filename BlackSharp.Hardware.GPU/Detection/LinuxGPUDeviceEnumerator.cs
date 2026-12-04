// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Provider;
using BlackSharp.Hardware.GPU.Sensors;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Discovers Linux GPU device entries exposed by the system.
    /// </summary>
    public sealed class LinuxGPUDeviceEnumerator : IGPUDeviceEnumerator
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxGPUDeviceEnumerator"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public LinuxGPUDeviceEnumerator(GPUHardwareProviderOptions options)
            : this(GetLinuxSysfsRoot(options))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxGPUDeviceEnumerator"/> class.
        /// </summary>
        /// <param name="sysfsRoot">The sysfs root used by the operation.</param>
        internal LinuxGPUDeviceEnumerator(string sysfsRoot)
        {
            _sysfsRoot = sysfsRoot ?? string.Empty;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared DRM card regex state used across component instances.
        /// </summary>
        private static readonly Regex s_drmCardRegex = new(@"^card\d+$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared PCI address regex state used across component instances.
        /// </summary>
        private static readonly Regex s_pciAddressRegex = new(
            @"^(?<segment>[0-9A-Fa-f]{4}):(?<bus>[0-9A-Fa-f]{2}):(?<device>[0-9A-Fa-f]{2})\.(?<function>[0-7])$",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the sysfs root state associated with this instance.
        /// </summary>
        private readonly string _sysfsRoot;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<GPUDeviceIdentity> GetDisplayAdapters()
        {
            if (string.IsNullOrWhiteSpace(_sysfsRoot))
            {
                return Array.Empty<GPUDeviceIdentity>();
            }

            var result     = new List<GPUDeviceIdentity>();
            var deviceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddDevices(FileUtilities.GetDirectoriesOrEmpty(Path.Combine(_sysfsRoot, "bus", "pci", "devices")), result, deviceKeys);

            var drmRoot = Path.Combine(_sysfsRoot, "class", "drm");

            AddDevices(
                FileUtilities.GetDirectoriesOrEmpty(drmRoot)
                    .Where(path => s_drmCardRegex.IsMatch(Path.GetFileName(path)))
                    .Select(path => Path.Combine(path, "device")),
                result,
                deviceKeys);

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves Linux sysfs root.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested Linux sysfs root.</returns>
        private static string GetLinuxSysfsRoot(GPUHardwareProviderOptions options)
        {
            return options?.LinuxSysfsRoot ?? "/sys";
        }

        /// <summary>
        /// Adds devices.
        /// </summary>
        /// <param name="devicePaths">The device paths involved in the operation.</param>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="deviceKeys">The device keys involved in the operation.</param>
        private static void AddDevices(
            IEnumerable<string> devicePaths,
            ICollection<GPUDeviceIdentity> result,
            ISet<string> deviceKeys)
        {
            // Convert each sysfs or DRM candidate into a unique GPU identity in stable path order.
            foreach (var devicePath in devicePaths.OrderBy(path => path, StringComparer.Ordinal))
            {
                try
                {
                    if (!TryCreateIdentity(result.Count, devicePath, out var identity))
                    {
                        continue;
                    }

                    var key = identity.PciAddress?.ToString();

                    if (string.IsNullOrWhiteSpace(key))
                    {
                        key = devicePath;
                    }

                    if (string.IsNullOrWhiteSpace(key)
                     || !deviceKeys.Add(key))
                    {
                        continue;
                    }

                    result.Add(identity);
                }
                catch
                {
                    // A single malformed or disappearing sysfs device must not abort discovery.
                }
            }
        }

        /// <summary>
        /// Builds device instance ID.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <param name="subsystemVendorID">The subsystem vendor identifier.</param>
        /// <param name="subsystemDeviceID">The subsystem device identifier.</param>
        /// <param name="revisionID">The revision identifier.</param>
        /// <returns>The constructed device instance ID value.</returns>
        private static string BuildDeviceInstanceID(
            ushort vendorID,
            ushort deviceID,
            ushort? subsystemVendorID,
            ushort? subsystemDeviceID,
            byte? revisionID)
        {
            var builder = new StringBuilder();

            builder.Append("PCI\\VEN_");
            builder.Append(vendorID.ToString("X4", CultureInfo.InvariantCulture));
            builder.Append("&DEV_");
            builder.Append(deviceID.ToString("X4", CultureInfo.InvariantCulture));

            if (subsystemVendorID.HasValue && subsystemDeviceID.HasValue)
            {
                builder.Append("&SUBSYS_");
                builder.Append(subsystemDeviceID.Value.ToString("X4", CultureInfo.InvariantCulture));
                builder.Append(subsystemVendorID.Value.ToString("X4", CultureInfo.InvariantCulture));
            }

            if (revisionID.HasValue)
            {
                builder.Append("&REV_");
                builder.Append(revisionID.Value.ToString("X2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        /// <summary>
        /// Reads uevent from the underlying device or platform.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>The uevent entries read from the underlying device or platform.</returns>
        private static IReadOnlyDictionary<string, string> ReadUevent(string devicePath)
        {
            // uevent is a transient key/value snapshot. Return the successfully parsed subset when a
            // line is malformed or the sysfs node disappears during hot-unplug.
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines;

            try
            {
                var path = Path.Combine(devicePath, "uevent");

                lines = File.Exists(path)
                    ? File.ReadAllLines(path)
                    : Array.Empty<string>();
            }
            catch
            {
                return result;
            }

            // Split every well-formed uevent assignment into the returned property map.
            foreach (var line in lines)
            {
                int separatorIndex = line.IndexOf('=');

                if (separatorIndex <= 0)
                {
                    continue;
                }

                result[line.Substring(0, separatorIndex)] = line.Substring(separatorIndex + 1).Trim();
            }

            return result;
        }

        /// <summary>
        /// Attempts to create identity.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="identity">When this method returns, contains the identity result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryCreateIdentity(int index, string devicePath, out GPUDeviceIdentity identity)
        {
            identity = null;

            // Accept only PCI display-class devices with readable vendor/device IDs; auxiliary DRM nodes are filtered out here.
            if (!Directory.Exists(devicePath)
             || !TryReadHexUInt32(Path.Combine(devicePath, "class"), out var classCode)
             || (classCode & 0xFF0000u) != 0x030000u
             || !TryReadHexUInt16(Path.Combine(devicePath, "vendor"), out var vendorID)
             || !TryReadHexUInt16(Path.Combine(devicePath, "device"), out var deviceID))
            {
                return false;
            }

            ushort? subsystemVendorID = TryReadHexUInt16(Path.Combine(devicePath, "subsystem_vendor"), out var parsedSubsystemVendorID)
                    ? parsedSubsystemVendorID
                    : null;
            ushort? subsystemDeviceID = TryReadHexUInt16(Path.Combine(devicePath, "subsystem_device"), out var parsedSubsystemDeviceID)
                    ? parsedSubsystemDeviceID
                    : null;
            byte? revisionID = TryReadHexByte(Path.Combine(devicePath, "revision"), out var parsedRevisionID)
                    ? parsedRevisionID
                    : null;
            var uevent = ReadUevent(devicePath);

            uevent.TryGetValue("PCI_SLOT_NAME", out var pciSlotName);
            uevent.TryGetValue("DRIVER", out var driver);

            var addressText = s_pciAddressRegex.IsMatch(Path.GetFileName(devicePath))
                ? Path.GetFileName(devicePath)
                : pciSlotName;

            TryParsePciAddress(addressText, out var pciAddress);

            var locationInformation = pciAddress == null
                ? string.Empty
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "PCI bus {0}, device {1}, function {2}",
                    pciAddress.Bus,
                    pciAddress.Device,
                    pciAddress.Function);
            var deviceInstanceID = BuildDeviceInstanceID(vendorID, deviceID, subsystemVendorID, subsystemDeviceID, revisionID);

            identity = new GPUDeviceIdentity(
                index,
                vendorID,
                deviceID,
                subsystemVendorID,
                subsystemDeviceID,
                revisionID,
                pciAddress,
                deviceInstanceID,
                string.Empty,
                string.Empty,
                GPUValueDecoder.GetVendorName(vendorID),
                driver,
                driver,
                locationInformation,
                devicePath,
                devicePath,
                new GPURegistryData());

            return true;
        }

        /// <summary>
        /// Attempts to parse hex.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseHex(string text, out uint value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            text = text.Trim();

            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(2);
            }

            return uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Attempts to parse PCI address.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <param name="address">When this method returns, contains the address result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParsePciAddress(string text, out GPUPciAddress address)
        {
            address = null;

            // Accept the canonical domain:bus:device.function form and parse every component as
            // hexadecimal before constructing the shared PCI address.
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var match = s_pciAddressRegex.Match(text.Trim());

            if (!match.Success
             || !ushort.TryParse(
                    match.Groups["segment"].Value,
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out var segment)
             || !byte.TryParse(match.Groups["bus"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var bus)
             || !byte.TryParse(
                    match.Groups["device"].Value,
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out var device)
             || !byte.TryParse(
                    match.Groups["function"].Value,
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out var function)
             || device > 31
             || function > 7)
            {
                return false;
            }

            address = new GPUPciAddress(segment, bus, device, function);

            return true;
        }

        /// <summary>
        /// Attempts to read hex byte.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadHexByte(string path, out byte value)
        {
            value = 0;

            if (!TryReadHexUInt32(path, out var parsed)
             || parsed > byte.MaxValue)
            {
                return false;
            }

            value = (byte)parsed;

            return true;
        }

        /// <summary>
        /// Attempts to read hexadecimal UInt16.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadHexUInt16(string path, out ushort value)
        {
            value = 0;

            if (!TryReadHexUInt32(path, out var parsed)
             || parsed > ushort.MaxValue)
            {
                return false;
            }

            value = (ushort)parsed;

            return true;
        }

        /// <summary>
        /// Attempts to read hexadecimal UInt32.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadHexUInt32(string path, out uint value)
        {
            value = 0;

            try
            {
                return File.Exists(path)
                    && TryParseHex(File.ReadAllText(path), out value);
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }
}
