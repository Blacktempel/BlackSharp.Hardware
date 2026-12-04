// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using System.Runtime.InteropServices;
using WindowsKernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.ACPI.Windows
{
    /// <summary>
    /// Enumerates the ACPI thermal-zone interfaces registered by the Windows ACPI driver.
    /// </summary>
    internal static class WindowsAcpiThermalDeviceEnumerator
    {
        #region Fields

        /// <summary>
        /// Identifies the Windows ACPI thermal-zone device interface class.
        /// </summary>
        private static readonly Guid ThermalZoneInterfaceID = new("4afa3d51-74a7-11d0-be5e-00a0c9062857");

        /// <summary>
        /// Locates the UTF-16 device path after the size field of the native detail record.
        /// </summary>
        private const int DetailPathOffset = sizeof(uint);

        #endregion

        #region Public

        /// <summary>
        /// Enumerates paths of present thermal-zone device interfaces.
        /// </summary>
        /// <returns>The paths of the currently available zones.</returns>
        public static IReadOnlyList<string> EnumerateDevicePaths()
        {
            return EnumerateDevicePaths(WindowsAcpiThermalSetupApi.Instance);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Enumerates thermal-zone device paths from a SetupAPI device interface set.
        /// </summary>
        /// <param name="setupApi">The source of device interfaces and their paths.</param>
        /// <returns>The paths of the interfaces resolved by the source.</returns>
        internal static IReadOnlyList<string> EnumerateDevicePaths(IWindowsAcpiThermalSetupApi setupApi)
        {
            var interfaceID = ThermalZoneInterfaceID;
            var deviceInfoSet = setupApi.OpenPresentInterfaces(ref interfaceID);

            if (deviceInfoSet == IntPtr.Zero || deviceInfoSet == WindowsKernel32.InvalidHandle)
            {
                return Array.Empty<string>();
            }

            var paths = new List<string>();

            try
            {
                // Enumerate all device interfaces for the ACPI thermal-zone class.
                for (uint index = 0; ; ++index)
                {
                    var interfaceData = new DeviceInterfaceData
                    {
                        Size = Marshal.SizeOf(typeof(DeviceInterfaceData)),
                    };

                    if (!setupApi.TryGetInterface(
                            deviceInfoSet,
                            ref interfaceID,
                            index,
                            ref interfaceData))
                    {
                        break;
                    }

                    if (TryGetDevicePath(setupApi, deviceInfoSet, ref interfaceData, out var path))
                    {
                        paths.Add(path);
                    }
                }
            }
            finally
            {
                setupApi.Close(deviceInfoSet);
            }

            return paths;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves a device-interface path using the size reported by SetupAPI.
        /// </summary>
        /// <param name="setupApi">The source of device interface details.</param>
        /// <param name="deviceInfoSet">The device information set.</param>
        /// <param name="interfaceData">The interface to resolve.</param>
        /// <param name="path">Receives the resolved path.</param>
        /// <returns><see langword="true"/> when a path was resolved.</returns>
        private static bool TryGetDevicePath(
            IWindowsAcpiThermalSetupApi setupApi,
            IntPtr deviceInfoSet,
            ref DeviceInterfaceData interfaceData,
            out string path)
        {
            path = string.Empty;

            setupApi.TryGetInterfaceDetail(
                deviceInfoSet,
                ref interfaceData,
                IntPtr.Zero,
                0,
                out var requiredSize);

            if (requiredSize < DetailPathOffset + sizeof(char) || requiredSize > int.MaxValue)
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
                        out var returnedSize)
                 || returnedSize < DetailPathOffset + sizeof(char)
                 || returnedSize > requiredSize)
                {
                    return false;
                }

                var maximumCharacters = ((int)returnedSize - DetailPathOffset) / sizeof(char);
                var text = Marshal.PtrToStringUni(IntPtr.Add(detailBuffer, DetailPathOffset), maximumCharacters);
                var terminator = text.IndexOf('\0');

                if (terminator <= 0)
                {
                    return false;
                }

                path = text.Substring(0, terminator);

                return !string.IsNullOrWhiteSpace(path);
            }
            finally
            {
                Marshal.FreeHGlobal(detailBuffer);
            }
        }

        #endregion
    }
}
