// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;
using System.Globalization;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;
using SetupApi                = BlackSharp.Core.Interop.Windows.Native.SetupApi;
using Win32ErrorCodes         = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;
using WindowsKernel32         = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.PSU.Interop
{
#pragma warning disable CA1416 // This call site is reachable on all platforms.

    /// <summary>
    /// Discovers USB xpress device entries exposed by the system.
    /// </summary>
    internal sealed class USBXpressDeviceEnumerator : IUSBXpressDeviceEnumerator
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of maximum device count.
        /// </summary>
        private const int MaximumDeviceCount = 8;

        /// <summary>
        /// Carries the device interface guid value exchanged with the native API.
        /// </summary>
        private static readonly Guid s_deviceInterfaceGuid = new("3C5E1462-5695-4E18-876B-F3F3D08AAF18");

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<USBXpressDeviceInfo> GetDevices()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return GetWindowsDevices();
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return GetLinuxDevices();
            }

            return Array.Empty<USBXpressDeviceInfo>();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to parse device ID.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryParseDeviceID(string devicePath, string prefix, out int value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(devicePath))
            {
                return false;
            }

            var offset = devicePath.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);

            if (offset < 0 || offset + prefix.Length + 4 > devicePath.Length)
            {
                return false;
            }

            return int.TryParse(
                devicePath.Substring(offset + prefix.Length, 4),
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out value);
        }

        /// <summary>
        /// Combines supported Linux USBXpress descriptors, preferring serial endpoints for a product.
        /// </summary>
        /// <param name="serialDevices">The serial endpoints selected by the USBXpress hardware ID filter.</param>
        /// <param name="usbDevices">The devices found through libusb.</param>
        /// <returns>The serial and remaining USB device descriptors.</returns>
        internal static IReadOnlyList<USBXpressDeviceInfo> MergeLinuxDevices(
            IEnumerable<SerialDeviceInfo> serialDevices,
            IEnumerable<USBXpressDeviceInfo> usbDevices)
        {
            var result = new List<USBXpressDeviceInfo>();

            // Convert each usable serial endpoint into a descriptor with the serial transport selected.
            foreach (var serialDevice in serialDevices)
            {
                if (!TryParseDeviceID(serialDevice.HardwareID, "VID_", out var vendorID)
                 || !TryParseDeviceID(serialDevice.HardwareID, "PID_", out var productID))
                {
                    continue;
                }

                result.Add(new USBXpressDeviceInfo(
                    serialDevice.PortName,
                    vendorID,
                    productID,
                    USBXpressTransportKind.SerialPort,
                    0,
                    0));
            }

            var serialProductIDs = new HashSet<int>(result.Select(item => item.ProductID));

            // Add each USB descriptor whose product ID is not represented by a serial endpoint.
            foreach (var device in usbDevices)
            {
                if (serialProductIDs.Contains(device.ProductID))
                {
                    continue;
                }

                result.Add(device);
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves Windows devices.
        /// </summary>
        /// <returns>The requested Windows devices entries.</returns>
        private static IReadOnlyList<USBXpressDeviceInfo> GetWindowsDevices()
        {
            var result        = new List<USBXpressDeviceInfo>();
            var interfaceGUID = s_deviceInterfaceGuid;

            var deviceInfoSet = SetupApi.SetupDiGetClassDevs(
                ref interfaceGUID,
                null,
                IntPtr.Zero,
                SetupApi.DigcfPresent | SetupApi.DigcfDeviceInterface);

            if (deviceInfoSet == WindowsKernel32.InvalidHandle)
            {
                return result;
            }

            // SetupAPI exposes the device path through a two-call detail query for each present interface.
            try
            {
                // Enumerate USBXpress interfaces up to the safety limit and retain supported device identities.
                for (uint index = 0; index < MaximumDeviceCount; ++index)
                {
                    var interfaceData = new DeviceInterfaceData
                    {
                        Size = Marshal.SizeOf(typeof(DeviceInterfaceData)),
                    };

                    if (!SetupApi.SetupDiEnumDeviceInterfaces(
                        deviceInfoSet,
                        IntPtr.Zero,
                        ref interfaceGUID,
                        index,
                        ref interfaceData))
                    {
                        if (Marshal.GetLastWin32Error() == Win32ErrorCodes.NoMoreItems)
                        {
                            break;
                        }

                        continue;
                    }

                    SetupApi.SetupDiGetDeviceInterfaceDetail(
                        deviceInfoSet,
                        ref interfaceData,
                        IntPtr.Zero,
                        0,
                        out var requiredSize,
                        IntPtr.Zero);

                    if (requiredSize <= sizeof(int))
                    {
                        continue;
                    }

                    var detailData = Marshal.AllocHGlobal(checked((int)requiredSize));

                    try
                    {
                        Marshal.WriteInt32(detailData, IntPtr.Size == 8 ? 8 : 6);

                        if (!SetupApi.SetupDiGetDeviceInterfaceDetail(
                            deviceInfoSet,
                            ref interfaceData,
                            detailData,
                            requiredSize,
                            out _,
                            IntPtr.Zero))
                        {
                            continue;
                        }

                        var devicePath = Marshal.PtrToStringUni(IntPtr.Add(detailData, sizeof(int)));

                        if (TryParseDeviceID(devicePath, "VID_", out var vendorID)
                         && TryParseDeviceID(devicePath, "PID_", out var productID))
                        {
                            result.Add(new USBXpressDeviceInfo(devicePath, vendorID, productID));
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(detailData);
                    }
                }
            }
            finally
            {
                SetupApi.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }

            return result;
        }

        /// <summary>
        /// Retrieves Linux devices.
        /// </summary>
        /// <returns>The requested Linux devices entries.</returns>
        private static IReadOnlyList<USBXpressDeviceInfo> GetLinuxDevices()
        {
            return MergeLinuxDevices(
                SerialDeviceEnumerator.GetDevices(IsSupportedHardwareID),
                LinuxUSBXpressDevice.EnumerateDevices());
        }

        /// <summary>
        /// Determines whether supported hardware ID.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedHardwareID(string hardwareID)
        {
            return TryParseDeviceID(hardwareID, "VID_", out var vendorID)
                && TryParseDeviceID(hardwareID, "PID_", out var productID)
                && USBXpressDeviceInfo.IsSupported(vendorID, productID);
        }

        #endregion

    }
#pragma warning restore CA1416
}
