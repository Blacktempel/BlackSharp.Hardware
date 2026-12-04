// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Enums;
using System.Runtime.InteropServices;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;
using WindowsKernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Battery.Devices.Windows
{
    /// <summary>
    /// Discovers Windows battery device entries exposed by the system.
    /// </summary>
    internal static class WindowsBatteryDeviceEnumerator
    {
        #region Fields

        /// <summary>
        /// Locates the device path after the size field of the interface detail record.
        /// </summary>
        private const int DetailPathOffset = sizeof(uint);

        /// <summary>
        /// Supplies native interface details for system battery discovery.
        /// </summary>
        private static readonly IWindowsBatterySetupApi s_setupApi = new WindowsBatterySetupApi();

        #endregion

        #region Public

        /// <summary>
        /// Retrieves system batteries.
        /// </summary>
        /// <returns>The requested system batteries entries.</returns>
        public static IReadOnlyList<BatteryDevice> GetSystemBatteries()
        {
            return GetSystemBatteries(s_setupApi, WindowsBatteryDeviceAccess.Instance);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Enumerates system batteries and opens their resolved interface paths.
        /// </summary>
        /// <param name="setupApi">The device interface source.</param>
        /// <param name="deviceAccess">The device handle and battery-query source.</param>
        /// <returns>The batteries that exposed a valid tag and system-battery capability.</returns>
        internal static IReadOnlyList<BatteryDevice> GetSystemBatteries(
            IWindowsBatterySetupApi setupApi,
            IBatteryDeviceAccess deviceAccess)
        {
            var result      = new List<BatteryDevice>();
            var batteryGuid = BatteryNativeMethods.BatteryDeviceInterfaceGuid;

            // SetupAPI yields one interface per present battery; invalid or transient devices are skipped individually.
            var deviceInfoSet = setupApi.OpenPresentInterfaces(ref batteryGuid);

            if (deviceInfoSet == IntPtr.Zero
             || deviceInfoSet == WindowsKernel32.InvalidHandle)
            {
                return result;
            }

            try
            {
                // Walk the battery device interfaces until SetupAPI reports that the enumeration is exhausted.
                for (uint index = 0; ; ++index)
                {
                    var interfaceData = new DeviceInterfaceData
                    {
                        Size = Marshal.SizeOf(typeof(DeviceInterfaceData)),
                    };

                    if (!setupApi.TryGetInterface(
                            deviceInfoSet,
                            ref batteryGuid,
                            index,
                            ref interfaceData,
                            out var errorCode))
                    {
                        if (errorCode == Win32ErrorCodes.NoMoreItems)
                        {
                            break;
                        }

                        continue;
                    }

                    if (TryGetDevicePath(setupApi, deviceInfoSet, ref interfaceData, out var devicePath)
                     && TryCreateDevice(devicePath, deviceAccess, out var device))
                    {
                        result.Add(device);
                    }
                }
            }
            finally
            {
                setupApi.Close(deviceInfoSet);
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Opens a battery interface and transfers its handle to an identified system battery.
        /// </summary>
        /// <param name="devicePath">The resolved battery interface path.</param>
        /// <param name="deviceAccess">The battery access used to open the handle and read its metadata.</param>
        /// <param name="device">Receives the system battery, if identified.</param>
        /// <returns><see langword="true"/> if the battery was created.</returns>
        private static bool TryCreateDevice(string devicePath, IBatteryDeviceAccess deviceAccess, out BatteryDevice device)
        {
            device = null;

            // Open each battery interface long enough to read its stable tag and capabilities before transferring handle ownership.
            var handle = deviceAccess.OpenDevice(devicePath);

            if (handle == null || handle.IsInvalid)
            {
                handle?.Dispose();

                return false;
            }

            try
            {
                if (!deviceAccess.TryQueryBatteryTag(handle, out var batteryTag, out _)
                 || batteryTag == 0)
                {
                    return false;
                }

                if (!deviceAccess.TryQueryBatteryInformation(handle, batteryTag, out var information, out _))
                {
                    return false;
                }

                if ((information.Capabilities & BatteryNativeMethods.BatterySystemBattery) == 0)
                {
                    return false;
                }

                var name         = deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatteryDeviceName     );
                var manufacturer = deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatteryManufactureName);
                var serialNumber = deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatterySerialNumber   );
                var uniqueID     = deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatteryUniqueID       );

                device = new BatteryDevice(
                    devicePath,
                    handle,
                    batteryTag,
                    information,
                    name,
                    manufacturer,
                    serialNumber,
                    uniqueID,
                    deviceAccess);

                handle = null;

                return true;
            }
            finally
            {
                handle?.Dispose();
            }
        }

        /// <summary>
        /// Resolves a device path from a size-checked UTF-16 detail record.
        /// </summary>
        /// <param name="setupApi">The source of device interface details.</param>
        /// <param name="deviceInfoSet">The open device set handle.</param>
        /// <param name="interfaceData">The interface whose detail record is queried.</param>
        /// <param name="devicePath">Receives the device path, or an empty string when none was returned.</param>
        /// <returns><see langword="true"/> if the detail record contains a path.</returns>
        private static bool TryGetDevicePath(
            IWindowsBatterySetupApi setupApi,
            IntPtr deviceInfoSet,
            ref DeviceInterfaceData interfaceData,
            out string devicePath)
        {
            // Query the battery interface detail size first. Skip the interface if the data query fails.
            devicePath = string.Empty;

            setupApi.TryGetInterfaceDetail(
                deviceInfoSet,
                ref interfaceData,
                IntPtr.Zero,
                0,
                out var requiredSize,
                out var errorCode);

            if (requiredSize < DetailPathOffset + sizeof(char)
             || requiredSize > int.MaxValue
             || errorCode != Win32ErrorCodes.InsufficientBuffer)
            {
                return false;
            }

            var detailBuffer = Marshal.AllocHGlobal((int)requiredSize);

            try
            {
                Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);

                if (!setupApi.TryGetInterfaceDetail(
                        deviceInfoSet,
                        ref interfaceData,
                        detailBuffer,
                        requiredSize,
                        out var returnedSize,
                        out _)
                 || returnedSize < DetailPathOffset + sizeof(char)
                 || returnedSize > requiredSize)
                {
                    return false;
                }

                int maximumCharacters = ((int)returnedSize - DetailPathOffset) / sizeof(char);
                var path = Marshal.PtrToStringUni(IntPtr.Add(detailBuffer, DetailPathOffset), maximumCharacters);
                var terminatorIndex = path.IndexOf('\0');

                if (terminatorIndex <= 0)
                {
                    return false;
                }

                devicePath = path.Substring(0, terminatorIndex);

                return !string.IsNullOrWhiteSpace(devicePath);
            }
            finally
            {
                Marshal.FreeHGlobal(detailBuffer);
            }
        }

        #endregion
    }
}
