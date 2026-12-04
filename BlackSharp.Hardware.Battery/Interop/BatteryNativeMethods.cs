// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop.Structures;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

using IoControlAccess = BlackSharp.Core.Interop.Windows.Enums.IoControlAccess;
using IoControlMethod = BlackSharp.Core.Interop.Windows.Enums.IoControlMethod;
using WindowsKernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Battery.Interop
{
    /// <summary>
    /// Provides the battery native methods implementation used by the hardware monitoring system.
    /// </summary>
    internal static class BatteryNativeMethods
    {
        #region Fields

        /// <summary>
        /// Carries the file device battery value exchanged with the native API.
        /// </summary>
        private const uint FileDeviceBattery = 0x00000029;

        /// <summary>
        /// Carries the battery capacity relative value exchanged with the native API.
        /// </summary>
        public const uint BatteryCapacityRelative = 0x40000000;

        /// <summary>
        /// Carries the battery is short term value exchanged with the native API.
        /// </summary>
        public const uint BatteryIsShortTerm      = 0x20000000;

        /// <summary>
        /// Carries the battery power charging value exchanged with the native API.
        /// </summary>
        public const uint BatteryPowerCharging    = 0x00000004;

        /// <summary>
        /// Carries the battery power critical value exchanged with the native API.
        /// </summary>
        public const uint BatteryPowerCritical    = 0x00000008;

        /// <summary>
        /// Carries the battery power discharging value exchanged with the native API.
        /// </summary>
        public const uint BatteryPowerDischarging = 0x00000002;

        /// <summary>
        /// Carries the battery power on line value exchanged with the native API.
        /// </summary>
        public const uint BatteryPowerOnLine      = 0x00000001;

        /// <summary>
        /// Carries the battery system battery value exchanged with the native API.
        /// </summary>
        public const uint BatterySystemBattery    = 0x80000000;

        /// <summary>
        /// Carries the battery unknown capacity value exchanged with the native API.
        /// </summary>
        public const uint BatteryUnknownCapacity  = 0xFFFFFFFF;

        /// <summary>
        /// Carries the battery unknown rate value exchanged with the native API.
        /// </summary>
        public const uint BatteryUnknownRate      = 0x80000000;

        /// <summary>
        /// Carries the battery unknown time value exchanged with the native API.
        /// </summary>
        public const uint BatteryUnknownTime      = 0xFFFFFFFF;

        /// <summary>
        /// Carries the battery unknown voltage value exchanged with the native API.
        /// </summary>
        public const uint BatteryUnknownVoltage   = 0xFFFFFFFF;

        /// <summary>
        /// Carries the IOCTL battery query tag value exchanged with the native API.
        /// </summary>
        public static readonly uint IoctlBatteryQueryTag         = WindowsKernel32.CtlCode(FileDeviceBattery, 0x10, IoControlMethod.Buffered, IoControlAccess.Read);

        /// <summary>
        /// Carries the IOCTL battery query information value exchanged with the native API.
        /// </summary>
        public static readonly uint IoctlBatteryQueryInformation = WindowsKernel32.CtlCode(FileDeviceBattery, 0x11, IoControlMethod.Buffered, IoControlAccess.Read);

        /// <summary>
        /// Carries the IOCTL battery query status value exchanged with the native API.
        /// </summary>
        public static readonly uint IoctlBatteryQueryStatus      = WindowsKernel32.CtlCode(FileDeviceBattery, 0x13, IoControlMethod.Buffered, IoControlAccess.Read);

        /// <summary>
        /// Carries the battery device interface guid value exchanged with the native API.
        /// </summary>
        public static readonly Guid BatteryDeviceInterfaceGuid = new(
            0x72631e54,
            0x78a4,
            0x11d0,
            0xbc,
            0xf7,
            0x00,
            0xaa,
            0x00,
            0xb7,
            0xb3,
            0x2a);

        #endregion

        #region Public

        /// <summary>
        /// Attempts to query string.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="query">The query used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryQueryString(SafeFileHandle handle, BatteryQueryInformation query, out string value)
        {
            return TryQueryString(handle, query, out value, out _);
        }

        /// <summary>
        /// Attempts to query string.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="query">The query used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryQueryString(
            SafeFileHandle handle,
            BatteryQueryInformation query,
            out string value,
            out int errorCode)
        {
            value     = string.Empty;
            errorCode = 0;

            var inputSize = Marshal.SizeOf(typeof(BatteryQueryInformation));
            const int OutputSize = 512;
            var inputBuffer  = Marshal.AllocHGlobal(inputSize);
            var outputBuffer = Marshal.AllocHGlobal(OutputSize);

            try
            {
                // DeviceIoControl expects the query structure and UTF-16 result in unmanaged buffers.
                Marshal.StructureToPtr(query, inputBuffer, false);

                var succeeded = WindowsKernel32.DeviceIoControl(
                    handle,
                    IoctlBatteryQueryInformation,
                    inputBuffer,
                    (uint)inputSize,
                    outputBuffer,
                    OutputSize,
                    out var bytesReturned,
                    IntPtr.Zero);

                if (!succeeded)
                {
                    errorCode = Marshal.GetLastWin32Error();

                    return false;
                }

                // Some battery drivers include the terminator in the byte count while others return no count at all.
                var result = bytesReturned >= 2
                    ? Marshal.PtrToStringUni(outputBuffer, Math.Max(0, (int)bytesReturned / 2))
                    : Marshal.PtrToStringUni(outputBuffer);

                value = TrimNullTerminator(result);

                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(inputBuffer);
                Marshal.FreeHGlobal(outputBuffer);
            }
        }

        /// <summary>
        /// Attempts to query UInt32.
        /// </summary>
        /// <typeparam name="TInput">The input type.</typeparam>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="controlCode">The control code used by the operation.</param>
        /// <param name="input">The input used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryQueryUInt32<TInput>(
            SafeFileHandle handle,
            uint controlCode,
            TInput input,
            out uint value)
            where TInput : unmanaged
        {
            return TryQueryUInt32(handle, controlCode, input, out value, out _);
        }

        /// <summary>
        /// Attempts to query UInt32.
        /// </summary>
        /// <typeparam name="TInput">The input type.</typeparam>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="controlCode">The control code used by the operation.</param>
        /// <param name="input">The input used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryQueryUInt32<TInput>(
            SafeFileHandle handle,
            uint controlCode,
            TInput input,
            out uint value,
            out int errorCode)
            where TInput : unmanaged
        {
            return WindowsKernel32.DeviceIoControl(handle, controlCode, input, out value, out _, out errorCode);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes trim null terminator for the battery native methods component.
        /// </summary>
        /// <param name="value">The value to use for trim null terminator.</param>
        /// <returns>The value produced by trim null terminator.</returns>
        internal static string TrimNullTerminator(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var nullIndex = value.IndexOf('\0');

            return nullIndex >= 0 ? value.Substring(0, nullIndex) : value;
        }

        #endregion
    }

}
