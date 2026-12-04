// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop.Enums;
using BlackSharp.Hardware.Battery.Interop.Structures;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Battery.Devices.Windows
{
    /// <summary>
    /// Defines the contract for battery device access operations.
    /// </summary>
    internal interface IBatteryDeviceAccess
    {
        #region Public

        /// <summary>
        /// Opens device.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>The value produced by open device.</returns>
        SafeFileHandle OpenDevice(string devicePath);

        /// <summary>
        /// Attempts to query battery information.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="information">When this method returns, contains the information result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryQueryBatteryInformation(
            SafeFileHandle handle,
            uint batteryTag,
            out BatteryInformation information,
            out int errorCode);

        /// <summary>
        /// Attempts to query battery tag.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">When this method returns, contains the battery tag result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryQueryBatteryTag(SafeFileHandle handle, out uint batteryTag, out int errorCode);

        /// <summary>
        /// Attempts to query UInt32.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="informationLevel">The information level used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryQueryUInt32(
            SafeFileHandle handle,
            uint batteryTag,
            BatteryQueryInformationLevel informationLevel,
            out uint value,
            out int errorCode);

        /// <summary>
        /// Attempts to read status.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="status">When this method returns, contains the status result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadStatus(SafeFileHandle handle, uint batteryTag, out BatteryStatus status, out int errorCode);

        /// <summary>
        /// Processes query string for the battery device access component.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="informationLevel">The information level used by the operation.</param>
        /// <returns>The value produced by query string.</returns>
        string QueryString(SafeFileHandle handle, uint batteryTag, BatteryQueryInformationLevel informationLevel);

        #endregion
    }
}
