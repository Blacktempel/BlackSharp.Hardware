// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Enums;
using BlackSharp.Hardware.Battery.Interop.Structures;
using Microsoft.Win32.SafeHandles;

using FileCreationDisposition = BlackSharp.Core.Interop.Windows.Enums.FileCreationDisposition;
using FileFlagsAndAttributes  = BlackSharp.Core.Interop.Windows.Enums.FileFlagsAndAttributes;
using FileShareMode           = BlackSharp.Core.Interop.Windows.Enums.FileShareMode;
using WindowsDesiredAccess    = BlackSharp.Core.Interop.Windows.Enums.DesiredAccess;
using WindowsKernel32         = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Battery.Devices.Windows
{
    /// <summary>
    /// Provides the Windows battery device access implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class WindowsBatteryDeviceAccess : IBatteryDeviceAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="WindowsBatteryDeviceAccess"/> class.
        /// </summary>
        private WindowsBatteryDeviceAccess()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared instance state used across component instances.
        /// </summary>
        public static readonly WindowsBatteryDeviceAccess Instance = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public SafeFileHandle OpenDevice(string devicePath)
        {
            return WindowsKernel32.CreateFileS(
                devicePath,
                WindowsDesiredAccess.GenericRead | WindowsDesiredAccess.GenericWrite,
                FileShareMode.Read | FileShareMode.Write,
                IntPtr.Zero,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal,
                IntPtr.Zero);
        }

        /// <inheritdoc/>
        public bool TryQueryBatteryInformation(
            SafeFileHandle handle,
            uint batteryTag,
            out BatteryInformation information,
            out int errorCode)
        {
            var query = new BatteryQueryInformation
            {
                BatteryTag       = batteryTag,
                InformationLevel = BatteryQueryInformationLevel.BatteryInformation,
            };

            return WindowsKernel32.DeviceIoControl(
                handle,
                BatteryNativeMethods.IoctlBatteryQueryInformation,
                query,
                out information,
                out _,
                out errorCode);
        }

        /// <inheritdoc/>
        public bool TryQueryBatteryTag(SafeFileHandle handle, out uint batteryTag, out int errorCode)
        {
            return BatteryNativeMethods.TryQueryUInt32(
                handle,
                BatteryNativeMethods.IoctlBatteryQueryTag,
                0u,
                out batteryTag,
                out errorCode);
        }

        /// <inheritdoc/>
        public bool TryQueryUInt32(
            SafeFileHandle handle,
            uint batteryTag,
            BatteryQueryInformationLevel informationLevel,
            out uint value,
            out int errorCode)
        {
            var query = new BatteryQueryInformation
            {
                BatteryTag       = batteryTag,
                InformationLevel = informationLevel,
            };

            return BatteryNativeMethods.TryQueryUInt32(
                handle,
                BatteryNativeMethods.IoctlBatteryQueryInformation,
                query,
                out value,
                out errorCode);
        }

        /// <inheritdoc/>
        public bool TryReadStatus(SafeFileHandle handle, uint batteryTag, out BatteryStatus status, out int errorCode)
        {
            var waitStatus = new BatteryWaitStatus
            {
                BatteryTag       = batteryTag,
            };

            return WindowsKernel32.DeviceIoControl(
                handle,
                BatteryNativeMethods.IoctlBatteryQueryStatus,
                waitStatus,
                out status,
                out _,
                out errorCode);
        }

        /// <inheritdoc/>
        public string QueryString(SafeFileHandle handle, uint batteryTag, BatteryQueryInformationLevel informationLevel)
        {
            var query = new BatteryQueryInformation
            {
                BatteryTag = batteryTag,
                InformationLevel = informationLevel,
            };

            return BatteryNativeMethods.TryQueryString(handle, query, out var value)
                 ? value
                 : string.Empty;
        }

        #endregion
    }
}
