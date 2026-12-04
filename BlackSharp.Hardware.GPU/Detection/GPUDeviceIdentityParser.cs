// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Parses platform data into GPU device identity values.
    /// </summary>
    public static class GPUDeviceIdentityParser
    {
        #region Fields

        /// <summary>
        /// Stores the shared device ID regex state used across component instances.
        /// </summary>
        private static readonly Regex s_deviceIDRegex     = new(@"VEN_([0-9A-Fa-f]{4}).*DEV_([0-9A-Fa-f]{4})", RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared location path regex state used across component instances.
        /// </summary>
        private static readonly Regex s_locationPathRegex = new(@"PCI\(([0-9A-Fa-f]{4})\)", RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared revision regex state used across component instances.
        /// </summary>
        private static readonly Regex s_revisionRegex     = new(@"REV_([0-9A-Fa-f]{2})", RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared subsystem regex state used across component instances.
        /// </summary>
        private static readonly Regex s_subsystemRegex    = new(@"SUBSYS_([0-9A-Fa-f]{8})", RegexOptions.CultureInvariant);

        #endregion

        #region Public

        /// <summary>
        /// Attempts to parse hardware IDs.
        /// </summary>
        /// <param name="hardwareIDs">The hardware IDs used by the operation.</param>
        /// <param name="vendorID">When this method returns, contains the vendor ID result.</param>
        /// <param name="deviceID">When this method returns, contains the device ID result.</param>
        /// <param name="subsystemVendorID">When this method returns, contains the subsystem vendor ID result.</param>
        /// <param name="subsystemDeviceID">When this method returns, contains the subsystem device ID result.</param>
        /// <param name="revisionID">When this method returns, contains the revision ID result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryParseHardwareIDs(
            IEnumerable<string> hardwareIDs,
            out ushort vendorID,
            out ushort deviceID,
            out ushort? subsystemVendorID,
            out ushort? subsystemDeviceID,
            out byte? revisionID)
        {
            vendorID          = 0;
            deviceID          = 0;
            subsystemVendorID = null;
            subsystemDeviceID = null;
            revisionID        = null;

            // Inspect every hardware ID because Windows may place the complete subsystem/revision form after a shorter entry.
            foreach (var hardwareID in hardwareIDs ?? Array.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(hardwareID))
                {
                    continue;
                }

                var deviceMatch = s_deviceIDRegex.Match(hardwareID);

                if (!deviceMatch.Success)
                {
                    continue;
                }

                vendorID = ParseUInt16(deviceMatch.Groups[1].Value);
                deviceID = ParseUInt16(deviceMatch.Groups[2].Value);

                var subsystemMatch = s_subsystemRegex.Match(hardwareID);

                if (subsystemMatch.Success)
                {
                    var subsystem = ParseUInt32(subsystemMatch.Groups[1].Value);

                    subsystemDeviceID = (ushort)(subsystem >> 16);
                    subsystemVendorID = (ushort)(subsystem & 0xFFFF);
                }

                var revisionMatch = s_revisionRegex.Match(hardwareID);

                if (revisionMatch.Success)
                {
                    revisionID = ParseByte(revisionMatch.Groups[1].Value);
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Attempts to create PCI address.
        /// </summary>
        /// <param name="busNumber">The bus number used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="locationInformation">The location information used by the operation.</param>
        /// <param name="locationPath">The location path used by the operation.</param>
        /// <returns>The value produced by try create PCI address.</returns>
        public static GPUPciAddress TryCreatePciAddress(
            uint? busNumber,
            uint? address,
            string locationInformation,
            string locationPath)
        {
            // Windows provides bus and packed device/function values through separate properties. Accept each component
            // independently because some drivers omit one property but populate a location string.
            var bus = busNumber.HasValue && busNumber.Value <= byte.MaxValue
                ? (byte?)busNumber.Value
                : null;

            byte? device   = null;
            byte? function = null;

            if (address.HasValue)
            {
                var  rawAddress  = address.Value;
                uint rawDevice   = (rawAddress >> 16) & 0xFFFF;
                uint rawFunction = rawAddress & 0xFFFF;

                if (rawDevice <= 31)
                {
                    device = (byte)rawDevice;
                }

                if (rawFunction <= 7)
                {
                    function = (byte)rawFunction;
                }
            }

            TryApplyLocationInformation(locationInformation, ref bus, ref device, ref function);

            // Location paths are the final fallback and fill only device/function components still missing after the
            // numeric properties and human-readable location information were parsed.
            TryApplyLocationPath(locationPath, ref device, ref function);

            if (!bus.HasValue && !device.HasValue && !function.HasValue)
            {
                return null;
            }

            return new GPUPciAddress(0, bus.GetValueOrDefault(), device.GetValueOrDefault(), function.GetValueOrDefault());
        }

        #endregion

        #region Private

        /// <summary>
        /// Parses byte.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The parsed byte value.</returns>
        private static byte ParseByte(string text)
        {
            return byte.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Parses UInt32.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The parsed UInt32 value.</returns>
        private static uint ParseUInt32(string text)
        {
            return uint.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Parses UInt16.
        /// </summary>
        /// <param name="text">The text used by the operation.</param>
        /// <returns>The parsed UInt16 value.</returns>
        private static ushort ParseUInt16(string text)
        {
            return ushort.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Attempts to apply location information.
        /// </summary>
        /// <param name="locationInformation">The location information used by the operation.</param>
        /// <param name="bus">The bus used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="function">The function used by the operation.</param>
        private static void TryApplyLocationInformation(
            string locationInformation,
            ref byte? bus,
            ref byte? device,
            ref byte? function)
        {
            if (string.IsNullOrWhiteSpace(locationInformation)
             || locationInformation.IndexOf("PCI", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return;
            }

            var matches = Regex.Matches(locationInformation, @"\d+");

            // The localized prose may vary, but Windows retains the numeric bus, device, and function order for PCI
            // locations. Existing numeric properties remain authoritative and are never replaced here.
            if (matches.Count < 3)
            {
                return;
            }

            if (!bus.HasValue && byte.TryParse(matches[0].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedBus))
            {
                bus = parsedBus;
            }

            if (!device.HasValue && byte.TryParse(matches[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedDevice))
            {
                device = parsedDevice;
            }

            if (!function.HasValue && byte.TryParse(matches[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedFunction))
            {
                function = parsedFunction;
            }
        }

        /// <summary>
        /// Attempts to apply location path.
        /// </summary>
        /// <param name="locationPath">The location path used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="function">The function used by the operation.</param>
        private static void TryApplyLocationPath(string locationPath, ref byte? device, ref byte? function)
        {
            // PCIROOT paths encode device and function in hexadecimal in the final PCI(...) component.
            if (string.IsNullOrWhiteSpace(locationPath))
            {
                return;
            }

            var matches = s_locationPathRegex.Matches(locationPath);

            if (matches.Count == 0)
            {
                return;
            }

            var value = matches[matches.Count - 1].Groups[1].Value;

            if (!ushort.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var pciPathValue))
            {
                return;
            }

            var parsedDevice   = (byte)((pciPathValue >> 8) & 0x1F);
            var parsedFunction = (byte)(pciPathValue & 0x7);

            if (!device.HasValue)
            {
                device = parsedDevice;
            }

            if (!function.HasValue)
            {
                function = parsedFunction;
            }
        }

        #endregion
    }
}
