// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Monitoring;
using System.Globalization;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Discovers microsoft storage spaces entries exposed by the system.
    /// </summary>
    internal class MicrosoftStorageSpacesEnumerator
    {
        #region Fields

        /// <summary>
        /// Defines the fixed physical drive fallback scan limit value used by this component.
        /// </summary>
        private const int PhysicalDriveFallbackScanLimit = 256;

        #endregion

        #region Public

        /// <summary>
        /// Processes enumerate for the microsoft storage spaces component.
        /// </summary>
        /// <param name="alreadyDetectedStorageDevices">
        /// The already detected storage devices involved in the operation.
        /// </param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="newlyDetectedStorageDevices">
        /// When this method returns, contains the newly detected storage devices result.
        /// </param>
        public static void Enumerate(List<StorageDevice> alreadyDetectedStorageDevices, IStorageIoControl ioControl, out List<StorageDevice> newlyDetectedStorageDevices)
        {
            if (!PlatformOperatingSystem.IsWindows()
             || alreadyDetectedStorageDevices == null
             || ioControl == null
             || !ContainsStorageSpacesAggregate(alreadyDetectedStorageDevices))
            {
                newlyDetectedStorageDevices = new List<StorageDevice>();

                return;
            }

            Enumerate(
                alreadyDetectedStorageDevices,
                ioControl,
                GetStorageSpacesPhysicalDriveNumbers(),
                out newlyDetectedStorageDevices);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes enumerate for the microsoft storage spaces component.
        /// </summary>
        /// <param name="alreadyDetectedStorageDevices">
        /// The already detected storage devices involved in the operation.
        /// </param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="candidatePhysicalDriveNumbers">
        /// The candidate physical drive numbers used by the operation.
        /// </param>
        /// <param name="newlyDetectedStorageDevices">
        /// When this method returns, contains the newly detected storage devices result.
        /// </param>
        internal static void Enumerate(
            List<StorageDevice> alreadyDetectedStorageDevices,
            IStorageIoControl ioControl,
            IEnumerable<uint> candidatePhysicalDriveNumbers,
            out List<StorageDevice> newlyDetectedStorageDevices)
        {
            // Correlate Storage Spaces virtual disks, physical members, and device paths before yielding probe candidates.
            newlyDetectedStorageDevices = new List<StorageDevice>();

            if (alreadyDetectedStorageDevices == null
             || ioControl == null
             || candidatePhysicalDriveNumbers == null
             || !ContainsStorageSpacesAggregate(alreadyDetectedStorageDevices))
            {
                return;
            }

            var knownStorageDeviceNumbers =
                CreateKnownStorageDeviceNumberSet(alreadyDetectedStorageDevices);

            // Create fallback disk models only for candidate drive numbers not already represented.
            foreach (var physicalDriveNumber in candidatePhysicalDriveNumbers)
            {
                if (knownStorageDeviceNumbers.Contains(physicalDriveNumber))
                {
                    continue;
                }

                var fallbackDevice =
                    TryCreatePhysicalDriveFallbackDevice(physicalDriveNumber, ioControl);

                if (fallbackDevice == null
                 || fallbackDevice.StorageDeviceNumber.HasValue
                 && knownStorageDeviceNumbers.Contains(fallbackDevice.StorageDeviceNumber.Value)
                 || !IsUsablePhysicalDriveFallbackDevice(fallbackDevice)
                 || StorageDeviceIdentityMatcher.FindBestMatch(alreadyDetectedStorageDevices, fallbackDevice) != null)
                {
                    continue;
                }

                ProbeTraceRecorder.Add(fallbackDevice, "Device added through Storage Spaces physical disk fallback.");
                newlyDetectedStorageDevices.Add(fallbackDevice);
                knownStorageDeviceNumbers.Add(fallbackDevice.StorageDeviceNumber ?? physicalDriveNumber);
            }
        }

        /// <summary>
        /// Attempts to parse physical drive number.
        /// </summary>
        /// <param name="value">The value to use for try parse physical drive number.</param>
        /// <param name="physicalDriveNumber">
        /// When this method returns, contains the physical drive number result.
        /// </param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryParsePhysicalDriveNumber(string value, out uint physicalDriveNumber)
        {
            physicalDriveNumber = 0;

            const string Prefix = "PhysicalDrive";

            if (string.IsNullOrWhiteSpace(value)
             || !value.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var numberPart = value.Substring(Prefix.Length);

            return uint.TryParse(numberPart, NumberStyles.None, CultureInfo.InvariantCulture, out physicalDriveNumber)
                && physicalDriveNumber < PhysicalDriveFallbackScanLimit;
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds physical drive number.
        /// </summary>
        /// <param name="physicalDriveNumbers">The physical drive numbers used by the operation.</param>
        /// <param name="physicalDriveNumber">The physical drive number used by the operation.</param>
        private static void AddPhysicalDriveNumber(List<uint> physicalDriveNumbers, uint physicalDriveNumber)
        {
            if (physicalDriveNumbers == null || physicalDriveNumbers.Contains(physicalDriveNumber))
            {
                return;
            }

            physicalDriveNumbers.Add(physicalDriveNumber);
        }

        /// <summary>
        /// Determines whether storage spaces aggregate.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ContainsStorageSpacesAggregate(List<StorageDevice> result)
        {
            if (result == null)
            {
                return false;
            }

            foreach (var device in result)
            {
                if (device.BusType == StorageBusType.Spaces || LooksLikeStorageSpacesAggregate(device))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Creates known storage device number set.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <returns>A new known storage device number set instance.</returns>
        private static HashSet<uint> CreateKnownStorageDeviceNumberSet(List<StorageDevice> devices)
        {
            var knownStorageDeviceNumbers = new HashSet<uint>();

            foreach (var device in devices)
            {
                if (device.StorageDeviceNumber.HasValue)
                {
                    knownStorageDeviceNumbers.Add(device.StorageDeviceNumber.Value);
                }
            }

            return knownStorageDeviceNumbers;
        }

        /// <summary>
        /// Attempts to create physical drive fallback device.
        /// </summary>
        /// <param name="physicalDriveNumber">The physical drive number used by the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns>The value produced by try create physical drive fallback device.</returns>
        private static StorageDevice TryCreatePhysicalDriveFallbackDevice(
            uint physicalDriveNumber,
            IStorageIoControl ioControl)
        {
            var physicalDrivePath = @"\\.\PhysicalDrive" + physicalDriveNumber.ToString(CultureInfo.InvariantCulture);

            // Validate that the synthesized PhysicalDrive path is openable before publishing a fallback device.
            var handle = ioControl.OpenDevice(
                physicalDrivePath,
                DesiredAccess.GenericRead,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            using (handle)
            {
                if (handle == null || handle.IsInvalid)
                {
                    return null;
                }
            }

            // PnP metadata is unavailable here, so seed a minimal identity and enrich it through standard probes.
            var device = new StorageDevice
            {
                DevicePath          = physicalDrivePath,
                AlternateDevicePath = physicalDrivePath,
                DeviceInstanceID    = string.Empty,
                ParentInstanceID    = string.Empty,
                DisplayName         = physicalDrivePath,
                DeviceDescription   = StorageTextConstants.DiskDrive,
                DeviceTypeLabel     = StorageTextConstants.DiskDrive,
                StorageDeviceNumber = physicalDriveNumber
            };

            StorageDetectionEngine.AttachStandardStorageProperties(device, ioControl);

            if (device.StorageDeviceNumber == null)
            {
                device.StorageDeviceNumber = physicalDriveNumber;
            }

            ApplyPhysicalDriveFallbackNames(device, physicalDrivePath);

            StorageDetectionEngine.SelectProbeStrategy(device);

            return device;
        }

        /// <summary>
        /// Determines whether usable physical drive fallback device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsUsablePhysicalDriveFallbackDevice(StorageDevice device)
        {
            if (device.BusType == StorageBusType.Virtual
             || device.BusType == StorageBusType.FileBackedVirtual
             || device.BusType == StorageBusType.Spaces)
            {
                return false;
            }

            if (LooksLikeVirtualOrAggregateDisk(device))
            {
                return false;
            }

            if (device.DiskSizeBytes <= 0
             && string.IsNullOrWhiteSpace(device.ProductName)
             && string.IsNullOrWhiteSpace(device.SerialNumber))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Processes looks like storage spaces aggregate for the microsoft storage spaces component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeStorageSpacesAggregate(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            return device.DisplayName.ContainsAny(
                    StringComparison.OrdinalIgnoreCase,
                    StorageTextConstants.MSStorageSpaceDevice,
                    StorageTextConstants.StorageSpace)
                || device.ProductName.ContainsAny(
                    StringComparison.OrdinalIgnoreCase,
                    StorageTextConstants.MSStorageSpaceDevice,
                    StorageTextConstants.StorageSpace)
                || device.DeviceDescription.ContainsAny(
                    StringComparison.OrdinalIgnoreCase,
                    StorageTextConstants.MSStorageSpaceDevice,
                    StorageTextConstants.StorageSpace)
                || device.DeviceTypeLabel.ContainsAny(
                    StringComparison.OrdinalIgnoreCase,
                    StorageTextConstants.MSStorageSpaceDevice,
                    StorageTextConstants.StorageSpace);
        }

        /// <summary>
        /// Processes looks like virtual or aggregate disk for the microsoft storage spaces component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeVirtualOrAggregateDisk(StorageDevice device)
        {
            return device.DisplayName.ContainsAny(
                    StringComparison.OrdinalIgnoreCase,
                    StorageTextConstants.MSStorageSpaceDevice,
                    StorageTextConstants.StorageSpace,
                    StorageTextConstants.VirtualDisk)
                || device.ProductName.ContainsAny(
                    StringComparison.OrdinalIgnoreCase,
                    StorageTextConstants.MSStorageSpaceDevice,
                    StorageTextConstants.StorageSpace,
                    StorageTextConstants.VirtualDisk)
                || device.DeviceDescription.ContainsAny(
                    StringComparison.OrdinalIgnoreCase,
                    StorageTextConstants.MSStorageSpaceDevice,
                    StorageTextConstants.StorageSpace,
                    StorageTextConstants.VirtualDisk);
        }

        /// <summary>
        /// Retrieves storage spaces physical drive numbers.
        /// </summary>
        /// <returns>The requested storage spaces physical drive numbers entries.</returns>
        private static List<uint> GetStorageSpacesPhysicalDriveNumbers()
        {
            var physicalDriveNumbers = new List<uint>();

            foreach (var physicalDriveNumber in EnumerateExistingDosPhysicalDriveNumbers())
            {
                AddPhysicalDriveNumber(physicalDriveNumbers, physicalDriveNumber);
            }

            physicalDriveNumbers.Sort();

            return physicalDriveNumbers;
        }

        /// <summary>
        /// Enumerates existing dos physical drive numbers.
        /// </summary>
        /// <returns>The enumerate existing dos physical drive numbers entries.</returns>
        private static IEnumerable<uint> EnumerateExistingDosPhysicalDriveNumbers()
        {
            var buffer = new char[256 * PhysicalDriveFallbackScanLimit];

            // A null device name asks Windows for the complete NUL-separated DOS-device name set.
            var length = Kernel32.QueryDosDevice(null, buffer, buffer.Length);

            if (length == 0)
            {
                yield break;
            }

            int start = 0;

            // Split the native multi-string buffer and extract every PhysicalDrive number it contains.
            for (int i = 0; i < length; ++i)
            {
                if (buffer[i] != '\0')
                {
                    continue;
                }

                // Each terminator closes one entry; only PhysicalDrive names are projected to numeric IDs.
                int nameLength = i - start;

                if (nameLength > 0 && TryParsePhysicalDriveNumber(new string(buffer, start, nameLength), out var physicalDriveNumber))
                {
                    yield return physicalDriveNumber;
                }

                start = i + 1;
            }
        }

        /// <summary>
        /// Applies physical drive fallback names.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="physicalDrivePath">The physical drive path used by the operation.</param>
        private static void ApplyPhysicalDriveFallbackNames(StorageDevice device, string physicalDrivePath)
        {
            var displayName = StringUtilities.FirstNonEmpty(device.ProductName, device.DisplayName, physicalDrivePath);

            device.DisplayName       = displayName;
            device.DeviceDescription = StringUtilities.FirstNonEmpty(device.DeviceDescription, StorageTextConstants.DiskDrive);
            device.DeviceTypeLabel   = StringUtilities.FirstNonEmpty(device.DeviceTypeLabel  , StorageTextConstants.DiskDrive);

            if (string.IsNullOrWhiteSpace(device.VendorName) && device.BusType == StorageBusType.Nvme)
            {
                device.VendorName = StorageTextConstants.Nvme;
            }
        }

        #endregion
    }
}
