// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Provides reusable operations for storage health.
    /// </summary>
    static class StorageHealthUtilities
    {
        #region Public

        /// <summary>
        /// Determines whether evaluate health.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool CanEvaluateHealth(StorageDevice device)
        {
            return device?.SmartAttributes != null
                && device.SmartAttributes.Count > 0
                && device.SupportsSmart;
        }

        /// <summary>
        /// Retrieves life health level.
        /// </summary>
        /// <param name="life">The life used by the operation.</param>
        /// <returns>The requested life health level.</returns>
        public static StorageLifeHealthLevel GetLifeHealthLevel(int? life)
        {
            if (!life.HasValue || life.Value < 0)
            {
                return StorageLifeHealthLevel.Unknown;
            }

            if (life.Value <= 4)
            {
                return StorageLifeHealthLevel.Bad;
            }

            if (life.Value <= 9)
            {
                return StorageLifeHealthLevel.Warning;
            }

            if (life.Value <= 10)
            {
                return StorageLifeHealthLevel.Caution;
            }

            return StorageLifeHealthLevel.Good;
        }

        /// <summary>
        /// Processes find SMART attribute for the storage health component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="attributeID">The attribute identifier.</param>
        /// <returns>The value produced by find SMART attribute.</returns>
        public static SmartAttributeEntry FindSmartAttribute(this StorageDevice device, byte attributeID)
        {
            if (device?.SmartAttributes == null)
            {
                return null;
            }

            foreach (var entry in device.SmartAttributes)
            {
                if (entry != null && entry.ID == attributeID)
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>
        /// Retrieves raw byte.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested raw byte.</returns>
        public static int GetRawByte(ulong rawValue, int index)
        {
            if (index < 0 || index > 7)
            {
                return 0;
            }

            return (int)((rawValue >> (index * 8)) & 0xFFUL);
        }

        /// <summary>
        /// Retrieves raw UInt32.
        /// </summary>
        /// <param name="entry">The entry used by the operation.</param>
        /// <returns>The requested raw UInt32.</returns>
        public static uint GetRawUInt32(this SmartAttributeEntry entry)
        {
            return entry == null ? 0U : (uint)(entry.RawValue & 0xFFFFFFFFUL);
        }

        /// <summary>
        /// Retrieves primary model.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested primary model.</returns>
        public static string GetPrimaryModel(this StorageDevice device)
        {
            var productName = StringUtilities.TrimNullPadding(device?.ProductName);

            if (!string.IsNullOrWhiteSpace(productName))
            {
                return productName;
            }

            return StringUtilities.TrimNullPadding(device?.DisplayName);
        }

        /// <summary>
        /// Determines whether duplicate SMART attribute IDs.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool HasDuplicateSmartAttributeIDs(this StorageDevice device)
        {
            var ids = new HashSet<byte>();

            foreach (var entry in device.SmartAttributes)
            {
                if (entry != null && !ids.Add(entry.ID))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether hdd sector caution attribute.
        /// </summary>
        /// <param name="attributeID">The attribute identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsHddSectorCautionAttribute(byte attributeID)
        {
            return attributeID == 0x05 || attributeID == 0xC5 || attributeID == 0xC6;
        }

        /// <summary>
        /// Determines whether hdd threshold monitored attribute.
        /// </summary>
        /// <param name="attributeID">The attribute identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsHddThresholdMonitoredAttribute(byte attributeID)
        {
            return (attributeID >= 0x01 && attributeID <= 0x0D)
                || attributeID == 0x16
                || (attributeID >= 0xBB && attributeID <= 0xBD)
                || (attributeID >= 0xBF && attributeID <= 0xC1)
                || (attributeID >= 0xC3 && attributeID <= 0xD1)
                || (attributeID >= 0xD3 && attributeID <= 0xD4)
                || (attributeID >= 0xDC && attributeID <= 0xE4)
                || (attributeID >= 0xE6 && attributeID <= 0xE7)
                || attributeID == 0xF0
                || attributeID == 0xFA
                || attributeID == 0xFE;
        }

        /// <summary>
        /// Determines whether NVMe.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsNvme(this StorageDevice device, SmartAttributeProfile profile)
        {
            return profile == SmartAttributeProfile.NVMe
                || device?.Nvme?.SmartLogData?.Length > 0;
        }

        /// <summary>
        /// Determines whether SSD like.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSsdLike(this SmartAttributeProfile profile)
        {
            return profile != SmartAttributeProfile.Unknown
                && profile != SmartAttributeProfile.Smart
                && profile != SmartAttributeProfile.NVMe;
        }

        /// <summary>
        /// Determines whether unsupported virtual NVMe.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsUnsupportedVirtualNvme(StorageDevice device)
        {
            return device.GetPrimaryModel().StartsWithAny(StringComparison.OrdinalIgnoreCase, "Parallels", "VMware", "QEMU");
        }

        /// <summary>
        /// Attempts to get NVMe available spare.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="spare">When this method returns, contains the spare result.</param>
        /// <param name="threshold">When this method returns, contains the threshold result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetNvmeAvailableSpare(StorageDevice device, out int spare, out int threshold)
        {
            spare     = 0;
            threshold = 0;

            var availableSpare =
                device.FindSmartAttribute(Constants.NvmeSmartAttributeIDs.AvailableSpare);
            var availableSpareThreshold =
                device.FindSmartAttribute(Constants.NvmeSmartAttributeIDs.AvailableSpareThreshold);

            if (availableSpare == null || availableSpareThreshold == null)
            {
                return false;
            }

            spare     = GetRawByte(availableSpare.RawValue         , 0);
            threshold = GetRawByte(availableSpareThreshold.RawValue, 0);

            return threshold > 0 && threshold <= 100;
        }

        #endregion
    }

    /// <summary>
    /// Defines the supported storage life health level values.
    /// </summary>
    enum StorageLifeHealthLevel
    {
        /// <summary>
        /// Indicates that the storage life health level value could not be determined.
        /// </summary>
        Unknown,

        /// <summary>
        /// Identifies the good storage life health level option.
        /// </summary>
        Good,

        /// <summary>
        /// Identifies the caution storage life health level option.
        /// </summary>
        Caution,

        /// <summary>
        /// Identifies the warning storage life health level option.
        /// </summary>
        Warning,

        /// <summary>
        /// Identifies the bad storage life health level option.
        /// </summary>
        Bad,
    }
}
