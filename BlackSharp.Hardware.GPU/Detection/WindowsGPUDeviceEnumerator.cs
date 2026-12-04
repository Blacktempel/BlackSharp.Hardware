// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.GPU.Interop.Windows;
using BlackSharp.Hardware.GPU.Models;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using AdvApi32 = BlackSharp.Core.Interop.Windows.Native.AdvApi32;
using SetupApi = BlackSharp.Core.Interop.Windows.Native.SetupApi;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;
using WindowsKernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Discovers Windows GPU device entries exposed by the system.
    /// </summary>
    public sealed class WindowsGPUDeviceEnumerator : IGPUDeviceEnumerator
    {
        #region Public

        /// <inheritdoc/>
        [ExcludeFromCodeCoverage]
        public IReadOnlyList<GPUDeviceIdentity> GetDisplayAdapters()
        {
            var result = new List<GPUDeviceIdentity>();
            var displayClassGuid = SetupApi.DisplayClassGuid;

            // Open a SetupAPI device set for the present display-class devices.
            var deviceInfoSet = SetupApi.SetupDiGetClassDevs(ref displayClassGuid, IntPtr.Zero, IntPtr.Zero, SetupApi.DigcfPresent);

            if (deviceInfoSet == IntPtr.Zero
             || deviceInfoSet == WindowsKernel32.InvalidHandle)
            {
                return result;
            }

            try
            {
                // Read each display-class device and add the identities with valid PCI identifiers.
                for (uint index = 0; ; ++index)
                {
                    var deviceInfoData = new DeviceInfoData
                    {
                        Size = Marshal.SizeOf(typeof(DeviceInfoData)),
                    };

                    if (!SetupApi.SetupDiEnumDeviceInfo(deviceInfoSet, index, ref deviceInfoData))
                    {
                        if (Marshal.GetLastWin32Error() == Win32ErrorCodes.NoMoreItems)
                        {
                            break;
                        }

                        continue;
                    }

                    if (TryCreateIdentity(result.Count, deviceInfoSet, ref deviceInfoData, out var identity))
                    {
                        result.Add(identity);
                    }
                }
            }
            finally
            {
                SetupApi.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }

            // Resolve WDDM adapter identities for the enumerated devices.
            if (result.Count > 0)
            {
                WindowsWddmAdapterDiscovery.MapAdapters(result);
            }

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes decode registry string for the Windows GPU device component.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <returns>The value produced by decode registry string.</returns>
        internal static string DecodeRegistryString(byte[] bytes, uint type)
        {
            // Decode both terminated and unterminated registry buffers while respecting the value type selected by SetupAPI.
            if (bytes == null || bytes.Length == 0)
            {
                return string.Empty;
            }

            var  length    = bytes.Length;
            bool isUnicode = type == AdvApi32.RegSz
                          || type == AdvApi32.RegMultiSz
                          || LooksLikeUnicodeString(bytes, length);

            if (isUnicode)
            {
                // Remove complete UTF-16 null characters. Trimming individual zero bytes would also remove the high
                // byte of the final ASCII-range character and truncate the decoded text by one character.
                while (length >= 2 && bytes[length - 1] == 0 && bytes[length - 2] == 0)
                {
                    length -= 2;
                }

                if ((length & 1) != 0)
                {
                    --length;
                }

                if (length <= 0)
                {
                    return string.Empty;
                }

                return Encoding.Unicode.GetString(bytes, 0, length)
                    .Replace('\0', ' ')
                    .Trim();
            }

            while (length > 0 && bytes[length - 1] == 0)
            {
                --length;
            }

            if (length <= 0)
            {
                return string.Empty;
            }

            return Encoding.ASCII.GetString(bytes, 0, length)
                .Replace('\0', ' ')
                .Trim();
        }

        /// <summary>
        /// Processes decode string list for the Windows GPU device component.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <returns>The decode string list entries.</returns>
        internal static IReadOnlyList<string> DecodeStringList(byte[] bytes, uint type)
        {
            if (type == AdvApi32.RegMultiSz)
            {
                var multiString = DecodeRegistryMultiString(bytes);

                if (string.IsNullOrWhiteSpace(multiString))
                {
                    return Array.Empty<string>();
                }

                return multiString
                    .Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(value => value.Trim())
                    .Where(value => value.Length > 0)
                    .ToArray();
            }

            var text = DecodeRegistryString(bytes, type);

            if (string.IsNullOrWhiteSpace(text))
            {
                return Array.Empty<string>();
            }

            return new[] { text };
        }

        /// <summary>
        /// Processes decode registry multi string for the Windows GPU device component.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <returns>The value produced by decode registry multi string.</returns>
        internal static string DecodeRegistryMultiString(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return string.Empty;
            }

            var length = bytes.Length;

            while (length >= 2 && bytes[length - 1] == 0 && bytes[length - 2] == 0)
            {
                length -= 2;
            }

            if (length <= 0)
            {
                return string.Empty;
            }

            return Encoding.Unicode.GetString(bytes, 0, length);
        }

        /// <summary>
        /// Processes decode UInt64 for the Windows GPU device component.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <returns>The value produced by decode UInt64.</returns>
        internal static ulong? DecodeUInt64(byte[] bytes, uint type)
        {
            if (bytes == null)
            {
                return null;
            }

            if ((type == AdvApi32.RegQword || type == AdvApi32.RegBinary)
             && bytes.Length >= sizeof(ulong))
            {
                return bytes.ToUInt64LittleEndian(0);
            }

            if ((type == AdvApi32.RegDword || type == AdvApi32.RegBinary)
             && bytes.Length >= sizeof(uint))
            {
                return bytes.ToUInt32LittleEndian(0);
            }

            return null;
        }

        /// <summary>
        /// Processes looks like unicode string for the Windows GPU device component.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool LooksLikeUnicodeString(byte[] bytes, int length)
        {
            if (length < 4 || (length & 1) != 0)
            {
                return false;
            }

            int zeroHighBytes     = 0;
            var sampledCharacters = Math.Min(length / 2, 32);

            for (int index = 0; index < sampledCharacters; ++index)
            {
                if (bytes[index * 2 + 1] == 0)
                {
                    ++zeroHighBytes;
                }
            }

            return zeroHighBytes >= sampledCharacters / 2;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to create identity.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <param name="identity">When this method returns, contains the identity result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        [ExcludeFromCodeCoverage]
        private static bool TryCreateIdentity(
            int index,
            IntPtr deviceInfoSet,
            ref DeviceInfoData deviceInfoData,
            out GPUDeviceIdentity identity)
        {
            identity = null;

            // PCI hardware IDs provide the mandatory numeric identity; descriptive properties are optional enrichment.
            var hardwareIDs = QueryStringListProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpHardwareId);

            if (!GPUDeviceIdentityParser.TryParseHardwareIDs(
                    hardwareIDs,
                    out var vendorID,
                    out var deviceID,
                    out var subsystemVendorID,
                    out var subsystemDeviceID,
                    out var revisionID))
            {
                return false;
            }

            var locationInformation = QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpLocationInformation);
            var locationPath        = QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpLocationPaths);
            var busNumber           = QueryUInt32Property(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpBusNumber);
            var address             = QueryUInt32Property(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpAddress);

            // Combine numeric bus/address data with textual location paths to tolerate incomplete SetupAPI properties.
            identity = new GPUDeviceIdentity(
                index,
                vendorID,
                deviceID,
                subsystemVendorID,
                subsystemDeviceID,
                revisionID,
                GPUDeviceIdentityParser.TryCreatePciAddress(busNumber, address, locationInformation, locationPath),
                QueryDeviceInstanceID(deviceInfoSet, ref deviceInfoData),
                QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpDeviceDescription),
                QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpFriendlyName),
                QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpManufacturer),
                QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpService),
                QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpDriver),
                locationInformation,
                locationPath,
                QueryStringProperty(deviceInfoSet, ref deviceInfoData, SetupApi.SpdrpPhysicalDeviceObjectName),
                QueryRegistryData(deviceInfoSet, ref deviceInfoData));

            return true;
        }

        /// <summary>
        /// Processes query device instance ID for the Windows GPU device component.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <returns>The value produced by query device instance ID.</returns>
        [ExcludeFromCodeCoverage]
        private static string QueryDeviceInstanceID(IntPtr deviceInfoSet, ref DeviceInfoData deviceInfoData)
        {
            SetupApi.SetupDiGetDeviceInstanceId(deviceInfoSet, ref deviceInfoData, IntPtr.Zero, 0, out var requiredSize);

            if (requiredSize == 0)
            {
                return string.Empty;
            }

            var buffer = Marshal.AllocHGlobal((int)(requiredSize * 2));

            try
            {
                if (!SetupApi.SetupDiGetDeviceInstanceId(deviceInfoSet, ref deviceInfoData, buffer, requiredSize, out _))
                {
                    return string.Empty;
                }

                return Marshal.PtrToStringUni(buffer) ?? string.Empty;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Processes query property bytes for the Windows GPU device component.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <param name="property">The property used by the operation.</param>
        /// <param name="propertyType">When this method returns, contains the property type result.</param>
        /// <returns>The query property bytes entries.</returns>
        [ExcludeFromCodeCoverage]
        private static byte[] QueryPropertyBytes(
            IntPtr deviceInfoSet,
            ref DeviceInfoData deviceInfoData,
            uint property,
            out uint propertyType)
        {
            propertyType = 0;

            // SetupAPI first reports the exact byte count and registry value type without writing data.
            SetupApi.SetupDiGetDeviceRegistryProperty(
                deviceInfoSet,
                ref deviceInfoData,
                property,
                out propertyType,
                IntPtr.Zero,
                0,
                out var requiredSize);

            if (requiredSize == 0)
            {
                return Array.Empty<byte>();
            }

            // Allocate unmanaged storage for the second call, then copy the opaque value for typed decoding upstream.
            var buffer = Marshal.AllocHGlobal((int)requiredSize);

            try
            {
                if (!SetupApi.SetupDiGetDeviceRegistryProperty(
                        deviceInfoSet,
                        ref deviceInfoData,
                        property,
                        out propertyType,
                        buffer,
                        requiredSize,
                        out _))
                {
                    return Array.Empty<byte>();
                }

                var bytes = new byte[checked((int)requiredSize)];

                Marshal.Copy(buffer, bytes, 0, bytes.Length);

                return bytes;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Processes query registry data for the Windows GPU device component.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <returns>The value produced by query registry data.</returns>
        [ExcludeFromCodeCoverage]
        private static GPURegistryData QueryRegistryData(IntPtr deviceInfoSet, ref DeviceInfoData deviceInfoData)
        {
            var key = SetupApi.SetupDiOpenDevRegKey(
                deviceInfoSet,
                ref deviceInfoData,
                SetupApi.DicsFlagGlobal,
                0,
                SetupApi.DiregDevice,
                AdvApi32.KeyRead);

            if (key == IntPtr.Zero || key == WindowsKernel32.InvalidHandle)
            {
                return new GPURegistryData();
            }

            try
            {
                var result = new GPURegistryData
                {
                    AdapterString = QueryRegistryString(key, "HardwareInformation.AdapterString"),
                    BiosString    = QueryRegistryString(key, "HardwareInformation.BiosString"   ),
                    ChipType      = QueryRegistryString(key, "HardwareInformation.ChipType"     ),
                    DacType       = QueryRegistryString(key, "HardwareInformation.DacType"      ),
                };

                result.MemorySizeBytes =
                    QueryRegistryUInt64(key, "HardwareInformation.qwMemorySize") ?? QueryRegistryUInt64(key, "HardwareInformation.MemorySize");

                return result;
            }
            finally
            {
                AdvApi32.RegCloseKey(key);
            }
        }

        /// <summary>
        /// Processes query registry string for the Windows GPU device component.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="valueName">The value name used by the operation.</param>
        /// <returns>The value produced by query registry string.</returns>
        [ExcludeFromCodeCoverage]
        private static string QueryRegistryString(IntPtr key, string valueName)
        {
            var bytes = QueryRegistryValue(key, valueName, out var type);

            return DecodeRegistryString(bytes, type);
        }

        /// <summary>
        /// Processes query registry UInt64 for the Windows GPU device component.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="valueName">The value name used by the operation.</param>
        /// <returns>The value produced by query registry UInt64.</returns>
        [ExcludeFromCodeCoverage]
        private static ulong? QueryRegistryUInt64(IntPtr key, string valueName)
        {
            var bytes = QueryRegistryValue(key, valueName, out var type);

            return DecodeUInt64(bytes, type);
        }

        /// <summary>
        /// Processes query registry value for the Windows GPU device component.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="valueName">The value name used by the operation.</param>
        /// <param name="type">When this method returns, contains the type result.</param>
        /// <returns>The query registry value entries.</returns>
        [ExcludeFromCodeCoverage]
        private static byte[] QueryRegistryValue(IntPtr key, string valueName, out uint type)
        {
            type = 0;

            // Query size and type first because registry values are variable-length and may not be strings.
            uint size = 0;
            var status = AdvApi32.RegQueryValueEx(key, valueName, IntPtr.Zero, out type, IntPtr.Zero, ref size);

            if (status == Win32ErrorCodes.FileNotFound || size == 0)
            {
                return Array.Empty<byte>();
            }

            var buffer = Marshal.AllocHGlobal((int)size);

            try
            {
                // Query again with the allocated buffer; Windows may update the actual size and type.
                status = AdvApi32.RegQueryValueEx(key, valueName, IntPtr.Zero, out type, buffer, ref size);

                if (status != Win32ErrorCodes.Success || size == 0)
                {
                    return Array.Empty<byte>();
                }

                var bytes = new byte[checked((int)size)];

                Marshal.Copy(buffer, bytes, 0, bytes.Length);

                return bytes;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Processes query string property for the Windows GPU device component.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <param name="property">The property used by the operation.</param>
        /// <returns>The value produced by query string property.</returns>
        [ExcludeFromCodeCoverage]
        private static string QueryStringProperty(IntPtr deviceInfoSet, ref DeviceInfoData deviceInfoData, uint property)
        {
            return DecodeRegistryString(QueryPropertyBytes(deviceInfoSet, ref deviceInfoData, property, out var type), type);
        }

        /// <summary>
        /// Processes query string list property for the Windows GPU device component.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <param name="property">The property used by the operation.</param>
        /// <returns>The query string list property entries.</returns>
        [ExcludeFromCodeCoverage]
        private static IReadOnlyList<string> QueryStringListProperty(
            IntPtr deviceInfoSet,
            ref DeviceInfoData deviceInfoData,
            uint property)
        {
            return DecodeStringList(QueryPropertyBytes(deviceInfoSet, ref deviceInfoData, property, out var type), type);
        }

        /// <summary>
        /// Processes query UInt32 property for the Windows GPU device component.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfoData">The device info data involved in the operation.</param>
        /// <param name="property">The property used by the operation.</param>
        /// <returns>The value produced by query UInt32 property.</returns>
        [ExcludeFromCodeCoverage]
        private static uint? QueryUInt32Property(IntPtr deviceInfoSet, ref DeviceInfoData deviceInfoData, uint property)
        {
            var bytes = QueryPropertyBytes(deviceInfoSet, ref deviceInfoData, property, out var type);
            var value = DecodeUInt64(bytes, type);

            return value.HasValue && value.Value <= uint.MaxValue
                 ? (uint?)value.Value
                 : null;
        }

        #endregion
    }
}
