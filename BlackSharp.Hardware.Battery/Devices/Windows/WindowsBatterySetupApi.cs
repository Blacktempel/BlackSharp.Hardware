// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Native;
using BlackSharp.Core.Interop.Windows.Structures;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Battery.Devices.Windows
{
    /// <summary>
    /// Queries Windows device interface records and captures failures for battery discovery.
    /// </summary>
    internal sealed class WindowsBatterySetupApi : IWindowsBatterySetupApi
    {
        #region Public

        /// <inheritdoc/>
        public IntPtr OpenPresentInterfaces(ref Guid interfaceID)
        {
            return SetupApi.SetupDiGetClassDevs(
                ref interfaceID,
                IntPtr.Zero,
                IntPtr.Zero,
                SetupApi.DigcfPresent | SetupApi.DigcfDeviceInterface);
        }

        /// <inheritdoc/>
        public bool TryGetInterface(IntPtr deviceInfoSet, ref Guid interfaceID, uint index, ref DeviceInterfaceData interfaceData, out int errorCode)
        {
            var succeeded = SetupApi.SetupDiEnumDeviceInterfaces(deviceInfoSet, IntPtr.Zero, ref interfaceID, index, ref interfaceData);
            errorCode = succeeded ? 0 : Marshal.GetLastWin32Error();

            return succeeded;
        }

        /// <inheritdoc/>
        public bool TryGetInterfaceDetail(
            IntPtr deviceInfoSet,
            ref DeviceInterfaceData interfaceData,
            IntPtr buffer,
            uint capacity,
            out uint requiredSize,
            out int errorCode)
        {
            var succeeded = SetupApi.SetupDiGetDeviceInterfaceDetail(
                deviceInfoSet, ref interfaceData, buffer, capacity, out requiredSize, IntPtr.Zero);

            errorCode = succeeded ? 0 : Marshal.GetLastWin32Error();

            return succeeded;
        }

        /// <inheritdoc/>
        public void Close(IntPtr deviceInfoSet)
        {
            SetupApi.SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        #endregion
    }
}
