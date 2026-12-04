// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Reads storage health status data from the underlying device or platform.
    /// </summary>
    internal static class StorageHealthStatusReader
    {
        #region Public

        /// <summary>
        /// Retrieves health status.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested health status.</returns>
        public static StorageHealthStatus? GetHealthStatus(StorageDevice device)
        {
            if (!StorageHealthUtilities.CanEvaluateHealth(device))
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            if (device.IsNvme(profile))
            {
                return GetNvmeStatus(device);
            }

            return GetAtaLikeStatus(device, profile);
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves NVMe status.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested NVMe status.</returns>
        private static StorageHealthStatus? GetNvmeStatus(StorageDevice device)
        {
            if (StorageHealthUtilities.IsUnsupportedVirtualNvme(device))
            {
                return null;
            }

            StorageHealthStatus? result = null;

            // The controller's critical-warning byte is authoritative and already combines the NVMe-defined fatal
            // conditions, so any set bit immediately produces a bad status.
            var criticalWarning = device.FindSmartAttribute(Constants.NvmeSmartAttributeIDs.CriticalWarning);

            if (criticalWarning != null && StorageHealthUtilities.GetRawByte(criticalWarning.RawValue, 0) > 0)
            {
                return StorageHealthStatus.Bad;
            }

            if (StorageHealthUtilities.TryGetNvmeAvailableSpare(device, out var spare, out var threshold))
            {
                if (spare < threshold)
                {
                    return StorageHealthStatus.Bad;
                }

                if (spare == threshold && threshold != 100)
                {
                    // Reaching, but not yet crossing, a meaningful spare threshold is surfaced as caution so callers can
                    // act before the controller raises its critical warning.
                    result = MaxStatus(result, StorageHealthStatus.Caution);
                }
            }

            result = MaxStatus(result, MapLifeToStatus(SmartAttributeSummaryReader.GetHealth(device)));

            return result;
        }

        /// <summary>
        /// Retrieves ATA like status.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>The requested ATA like status.</returns>
        private static StorageHealthStatus? GetAtaLikeStatus(StorageDevice device, SmartAttributeProfile profile)
        {
            // Duplicate IDs indicate a malformed or incorrectly decoded SMART page. Refuse to infer health from an
            // ambiguous attribute set.
            if (device.HasDuplicateSmartAttributeIDs())
            {
                return null;
            }

            var isSsd = profile.IsSsdLike();

            bool                 hasKnownBasis = false;
            StorageHealthStatus? result        = null;

            // SSD and HDD profiles intentionally use different evidence: SSDs rely on normalized thresholds and life,
            // while HDDs additionally treat pending or reallocated sectors as caution conditions.
            if (isSsd)
            {
                if (HasSsdThresholdFailure(device))
                {
                    return StorageHealthStatus.Bad;
                }

                if (HasAnySsdThresholdAttribute(device))
                {
                    hasKnownBasis = true;
                }
            }
            else
            {
                if (HasHddThresholdFailure(device))
                {
                    return StorageHealthStatus.Bad;
                }

                if (HasHddSectorCaution(device))
                {
                    result        = MaxStatus(result, StorageHealthStatus.Caution);
                    hasKnownBasis = true;
                }

                if (HasAnyHddThresholdAttribute(device) || HasAnyHddSectorAttribute(device))
                {
                    hasKnownBasis = true;
                }
            }

            var life       = SmartAttributeSummaryReader.GetHealth(device);
            var lifeStatus = MapLifeToStatus(life);

            if (lifeStatus.HasValue)
            {
                result        = MaxStatus(result, lifeStatus);
                hasKnownBasis = true;
            }

            if (!hasKnownBasis)
            {
                // Do not report Good merely because no failure was found. At least one understood threshold, sector
                // counter, or life estimate is required to make a health statement.
                return null;
            }

            return result ?? StorageHealthStatus.Good;
        }

        /// <summary>
        /// Maps life to status.
        /// </summary>
        /// <param name="life">The life used by the operation.</param>
        /// <returns>The value produced by map life to status.</returns>
        private static StorageHealthStatus? MapLifeToStatus(int? life)
        {
            switch (StorageHealthUtilities.GetLifeHealthLevel(life))
            {
                case StorageLifeHealthLevel.Good:
                    return StorageHealthStatus.Good;
                case StorageLifeHealthLevel.Caution:
                    return StorageHealthStatus.Caution;
                case StorageLifeHealthLevel.Warning:
                    return StorageHealthStatus.Warning;
                case StorageLifeHealthLevel.Bad:
                    return StorageHealthStatus.Bad;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Processes max status for the storage health status component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>The value produced by max status.</returns>
        private static StorageHealthStatus? MaxStatus(StorageHealthStatus? left, StorageHealthStatus? right)
        {
            if (!left.HasValue)
            {
                return right;
            }

            if (!right.HasValue)
            {
                return left;
            }

            return GetSeverity(right.Value) > GetSeverity(left.Value) ? right : left;
        }

        /// <summary>
        /// Retrieves severity.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>The requested severity.</returns>
        private static int GetSeverity(StorageHealthStatus status)
        {
            switch (status)
            {
                case StorageHealthStatus.Good:
                    return 0;
                case StorageHealthStatus.Caution:
                    return 1;
                case StorageHealthStatus.Warning:
                    return 2;
                case StorageHealthStatus.Bad:
                    return 3;
                default:
                    return -1;
            }
        }

        /// <summary>
        /// Determines whether SSD threshold failure.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasSsdThresholdFailure(StorageDevice device)
        {
            // Check every portable SSD threshold except the vendor-dependent temperature attribute.
            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null)
                {
                    continue;
                }

                if (entry.ID == 0xC2)
                {
                    // Attribute C2 is temperature on common profiles; its normalized value and threshold are not a
                    // portable failure indicator across SSD vendors.
                    continue;
                }

                if (entry.ThresholdValue != 0 && entry.CurrentValue < entry.ThresholdValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether any SSD threshold attribute.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasAnySsdThresholdAttribute(StorageDevice device)
        {
            // Determine whether any usable non-temperature SSD threshold is available for evaluation.
            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null)
                {
                    continue;
                }

                if (entry.ID == 0xC2)
                {
                    continue;
                }

                if (entry.ThresholdValue != 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether hdd threshold failure.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasHddThresholdFailure(StorageDevice device)
        {
            // Check each monitored HDD attribute for a normalized value below its declared threshold.
            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null)
                {
                    continue;
                }

                if (StorageHealthUtilities.IsHddThresholdMonitoredAttribute(entry.ID)
                 && entry.ThresholdValue != 0
                 && entry.CurrentValue < entry.ThresholdValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether any hdd threshold attribute.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasAnyHddThresholdAttribute(StorageDevice device)
        {
            // Determine whether the device exposes any threshold-bearing HDD health attribute.
            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null)
                {
                    continue;
                }

                if (StorageHealthUtilities.IsHddThresholdMonitoredAttribute(entry.ID)
                 && entry.ThresholdValue != 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether hdd sector caution.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasHddSectorCaution(StorageDevice device)
        {
            // Inspect each sector-health attribute for a meaningful non-zero raw count.
            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null || !StorageHealthUtilities.IsHddSectorCautionAttribute(entry.ID))
                {
                    continue;
                }

                var raw = entry.GetRawUInt32();

                // All-one raw data is a common unavailable sentinel and must not be mistaken for billions of bad sectors.
                if (raw != 0 && raw != uint.MaxValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether any hdd sector attribute.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasAnyHddSectorAttribute(StorageDevice device)
        {
            foreach (var entry in device.SmartAttributes)
            {
                if (entry != null && StorageHealthUtilities.IsHddSectorCautionAttribute(entry.ID))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
