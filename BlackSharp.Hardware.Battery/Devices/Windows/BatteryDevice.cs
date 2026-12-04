// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Enums;
using BlackSharp.Hardware.Battery.Interop.Structures;
using BlackSharp.Hardware.Battery.Models;
using BlackSharp.Hardware.Battery.Utilities;
using Microsoft.Win32.SafeHandles;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;

namespace BlackSharp.Hardware.Battery.Devices.Windows
{
    /// <summary>
    /// Provides the battery device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class BatteryDevice : IBatteryDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="BatteryDevice"/> class.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="uniqueID">The unique identifier.</param>
        public BatteryDevice(
            string devicePath,
            SafeFileHandle handle,
            uint batteryTag,
            BatteryInformation information,
            string name,
            string manufacturer,
            string serialNumber,
            string uniqueID)
            : this(
                devicePath,
                handle,
                batteryTag,
                information,
                name,
                manufacturer,
                serialNumber,
                uniqueID,
                WindowsBatteryDeviceAccess.Instance)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="BatteryDevice"/> class.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="uniqueID">The unique identifier.</param>
        /// <param name="deviceAccess">The device access involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handle"/> is <see langword="null"/>.
        /// </exception>
        internal BatteryDevice(
            string devicePath,
            SafeFileHandle handle,
            uint batteryTag,
            BatteryInformation information,
            string name,
            string manufacturer,
            string serialNumber,
            string uniqueID,
            IBatteryDeviceAccess deviceAccess)
        {
            DevicePath = devicePath ?? string.Empty;

            _handle       = handle       ?? throw new ArgumentNullException(nameof(handle      ));
            _deviceAccess = deviceAccess ?? throw new ArgumentNullException(nameof(deviceAccess));

            ApplyBatteryMetadata(batteryTag, information, name, manufacturer, serialNumber, uniqueID);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device access state associated with this instance.
        /// </summary>
        private readonly IBatteryDeviceAccess _deviceAccess;

        /// <summary>
        /// Stores the handle state associated with this instance.
        /// </summary>
        private SafeFileHandle _handle;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public uint BatteryTag { get; private set; }

        /// <inheritdoc/>
        public double? ChargeLevel => null;

        /// <inheritdoc/>
        public bool IsChargeLevelEstimated => false;

        /// <inheritdoc/>
        public BatteryChemistry Chemistry { get; private set; }

        /// <inheritdoc/>
        public string ChemistryCode { get; private set; }

        /// <inheritdoc/>
        public string DevicePath { get; }

        /// <inheritdoc/>
        public BatteryInformation Information { get; private set; }

        /// <inheritdoc/>
        public bool IsAttached => !_disposed
                               && _handle != null
                               && !_handle.IsInvalid
                               && BatteryTag != 0;

        /// <inheritdoc/>
        public string Manufacturer { get; private set; }

        /// <inheritdoc/>
        public string Name { get; private set; }

        /// <inheritdoc/>
        public string SerialNumber { get; private set; }

        /// <inheritdoc/>
        public string UniqueID { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _handle?.Dispose();
        }

        /// <inheritdoc/>
        public bool TryReadEstimatedTime(out uint seconds)
        {
            return TryQueryUInt32(BatteryQueryInformationLevel.BatteryEstimatedTime, out seconds);
        }

        /// <inheritdoc/>
        public bool TryReadStatus(out BatteryStatus status)
        {
            status = default(BatteryStatus);

            if (!EnsureAttached())
            {
                return false;
            }

            if (TryReadStatusCore(out status, out var errorCode))
            {
                return true;
            }

            // Battery tags are invalidated when a pack is removed or re-enumerated. Reopen once and retry with the
            // replacement tag before reporting a transient hot-plug event as a failed sample.
            if (!TryRecoverFromReadError(errorCode))
            {
                return false;
            }

            if (TryReadStatusCore(out status, out errorCode))
            {
                return true;
            }

            if (IsStaleBatteryTagError(errorCode))
            {
                Detach();
            }

            return false;
        }

        /// <inheritdoc/>
        public bool TryReadTemperature(out uint tenthsKelvin)
        {
            return TryQueryUInt32(BatteryQueryInformationLevel.BatteryTemperature, out tenthsKelvin);
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies battery metadata.
        /// </summary>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="uniqueID">The unique identifier.</param>
        private void ApplyBatteryMetadata(
            uint batteryTag,
            BatteryInformation information,
            string name,
            string manufacturer,
            string serialNumber,
            string uniqueID)
        {
            BatteryTag    = batteryTag;
            Information   = information;
            Name          = string.IsNullOrWhiteSpace(name) ? "Battery" : name;
            Manufacturer  = manufacturer ?? string.Empty;
            SerialNumber  = serialNumber ?? string.Empty;
            UniqueID      = uniqueID     ?? string.Empty;
            ChemistryCode = BatteryValueDecoder.FormatChemistryCode(Information.GetChemistry());
            Chemistry     = BatteryValueDecoder.DecodeChemistry(Information.GetChemistry());
        }

        /// <summary>
        /// Processes detach for the battery device component.
        /// </summary>
        private void Detach()
        {
            _handle?.Dispose();

            _handle       = null;
            BatteryTag    = 0;
            Information   = default(BatteryInformation);
            Chemistry     = BatteryChemistry.Unknown;
            ChemistryCode = string.Empty;
        }

        /// <summary>
        /// Ensures attached.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool EnsureAttached()
        {
            if (_disposed)
            {
                return false;
            }

            return IsAttached || TryReopenDevice();
        }

        /// <summary>
        /// Determines whether stale battery tag error.
        /// </summary>
        /// <param name="errorCode">The error code used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsStaleBatteryTagError(int errorCode)
        {
            return errorCode == Win32ErrorCodes.NoSuchDevice
                || errorCode == Win32ErrorCodes.FileNotFound;
        }

        /// <summary>
        /// Attempts to query UInt32.
        /// </summary>
        /// <param name="informationLevel">The information level used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryQueryUInt32(BatteryQueryInformationLevel informationLevel, out uint value)
        {
            value = 0;

            if (!EnsureAttached())
            {
                return false;
            }

            if (TryQueryUInt32Core(informationLevel, out value, out var errorCode))
            {
                return true;
            }

            // Scalar queries use the same tag lifetime as status reads, so they get one controlled reattachment
            // attempt as well. Repeated failure leaves the caller's output at its safe zero value.
            if (!TryRecoverFromReadError(errorCode))
            {
                return false;
            }

            if (TryQueryUInt32Core(informationLevel, out value, out errorCode))
            {
                return true;
            }

            if (IsStaleBatteryTagError(errorCode))
            {
                Detach();
            }

            return false;
        }

        /// <summary>
        /// Attempts to apply battery tag.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryApplyBatteryTag(SafeFileHandle handle, uint batteryTag)
        {
            if (!_deviceAccess.TryQueryBatteryInformation(handle, batteryTag, out var information, out _))
            {
                return false;
            }

            if ((information.Capabilities & BatteryNativeMethods.BatterySystemBattery) == 0)
            {
                // The battery class also enumerates UPS and short-term devices. Only system batteries belong in the
                // laptop/host battery provider.
                return false;
            }

            // Metadata queries are best-effort; a valid battery remains usable even when its firmware omits one of
            // the optional descriptive strings.
            var name         = _deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatteryDeviceName     );
            var manufacturer = _deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatteryManufactureName);
            var serialNumber = _deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatterySerialNumber   );
            var uniqueID     = _deviceAccess.QueryString(handle, batteryTag, BatteryQueryInformationLevel.BatteryUniqueID       );

            ApplyBatteryMetadata(batteryTag, information, name, manufacturer, serialNumber, uniqueID);

            return true;
        }

        /// <summary>
        /// Attempts to recover from read error.
        /// </summary>
        /// <param name="errorCode">The error code used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryRecoverFromReadError(int errorCode)
        {
            if (!IsStaleBatteryTagError(errorCode))
            {
                return false;
            }

            if (TryRefreshBatteryTag(_handle))
            {
                return true;
            }

            return TryReopenDevice();
        }

        /// <summary>
        /// Attempts to refresh battery tag.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryRefreshBatteryTag(SafeFileHandle handle)
        {
            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            if (!_deviceAccess.TryQueryBatteryTag(handle, out var batteryTag, out _)
             || batteryTag == 0)
            {
                return false;
            }

            return TryApplyBatteryTag(handle, batteryTag);
        }

        /// <summary>
        /// Attempts to read status core.
        /// </summary>
        /// <param name="status">When this method returns, contains the status result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadStatusCore(out BatteryStatus status, out int errorCode)
        {
            return _deviceAccess.TryReadStatus(_handle, BatteryTag, out status, out errorCode);
        }

        /// <summary>
        /// Attempts to query UInt32 core.
        /// </summary>
        /// <param name="informationLevel">The information level used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <param name="errorCode">When this method returns, contains the error code result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryQueryUInt32Core(BatteryQueryInformationLevel informationLevel, out uint value, out int errorCode)
        {
            return _deviceAccess.TryQueryUInt32(_handle, BatteryTag, informationLevel, out value, out errorCode);
        }

        /// <summary>
        /// Attempts to reopen device.
        /// </summary>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReopenDevice()
        {
            // Drop the old tag and handle first because battery tags become invalid after hot-plug events.
            Detach();

            if (string.IsNullOrWhiteSpace(DevicePath))
            {
                return false;
            }

            var handle = _deviceAccess.OpenDevice(DevicePath);

            if (handle == null || handle.IsInvalid)
            {
                handle?.Dispose();

                return false;
            }

            try
            {
                if (!TryRefreshBatteryTag(handle))
                {
                    return false;
                }

                // Transfer ownership only after the replacement handle has produced a valid battery tag.
                _handle = handle;
                handle  = null;

                return true;
            }
            finally
            {
                handle?.Dispose();
            }
        }

        #endregion
    }
}
