// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Localization;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Reads storage health status reason data from the underlying device or platform.
    /// </summary>
    internal static class StorageHealthStatusReasonReader
    {
        #region Public

        /// <summary>
        /// Retrieves health status reason.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested health status reason.</returns>
        public static string GetHealthStatusReason(StorageDevice device)
        {
            return GetHealthStatusReason(device, Storage.GetTextProvider());
        }

        /// <summary>
        /// Retrieves health status reason.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested health status reason.</returns>
        public static string GetHealthStatusReason(StorageDevice device, CultureInfo culture)
        {
            return GetHealthStatusReason(device, Storage.GetTextProvider(culture));
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves health status reason.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <returns>The requested health status reason.</returns>
        private static string GetHealthStatusReason(StorageDevice device, ILocalizedTextProvider textProvider)
        {
            if (!StorageHealthUtilities.CanEvaluateHealth(device))
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            if (device.IsNvme(profile))
            {
                return BuildNvmeReason(device, textProvider);
            }

            return BuildAtaLikeReason(device, profile, textProvider);
        }

        /// <summary>
        /// Builds NVMe reason.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <returns>The constructed NVMe reason value.</returns>
        private static string BuildNvmeReason(StorageDevice device, ILocalizedTextProvider textProvider)
        {
            // Some virtual NVMe adapters return synthetic SMART bytes that must not be presented
            // as a real device-health diagnosis.
            if (StorageHealthUtilities.IsUnsupportedVirtualNvme(device))
            {
                return null;
            }

            var builder = new StringBuilder();

            var criticalWarning = device.FindSmartAttribute(Constants.NvmeSmartAttributeIDs.CriticalWarning);

            if (criticalWarning != null)
            {
                var criticalWarningValue = StorageHealthUtilities.GetRawByte(criticalWarning.RawValue, 0);

                AppendNvmeCriticalWarningReasons(builder, textProvider, criticalWarningValue);
            }

            if (StorageHealthUtilities.TryGetNvmeAvailableSpare(device, out var spare, out var threshold))
            {
                // Equality is noteworthy unless the firmware uses the non-actionable 100% value.
                if (spare < threshold)
                {
                    AppendLine(builder, Format(textProvider, StorageHealthStatusReasonTextKeys.NvmeAvailableSpareBelowThreshold, spare, threshold));
                }
                else if (spare == threshold && threshold != 100)
                {
                    AppendLine(builder, Format(textProvider, StorageHealthStatusReasonTextKeys.NvmeAvailableSpareAtThreshold, spare, threshold));
                }
            }

            AppendLifeReason(builder, textProvider, SmartAttributeSummaryReader.GetHealth(device));

            return builder.Length == 0 ? null : builder.ToString();
        }

        /// <summary>
        /// Builds ATA like reason.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <returns>The constructed ATA like reason value.</returns>
        private static string BuildAtaLikeReason(
            StorageDevice device,
            SmartAttributeProfile profile,
            ILocalizedTextProvider textProvider)
        {
            // Duplicate IDs make profile-based interpretation ambiguous, particularly when vendor
            // firmware repurposes standard attribute numbers.
            if (device.HasDuplicateSmartAttributeIDs())
            {
                return null;
            }

            var builder = new StringBuilder();

            var isSsd = profile.IsSsdLike();

            // Evaluate every SMART attribute and append the profile-appropriate health reason when it fails.
            foreach (var entry in device.SmartAttributes)
            {
                if (entry == null)
                {
                    continue;
                }

                if (isSsd)
                {
                    // SSD profiles use their declared thresholds broadly, while temperature C2 is
                    // handled separately and should not become a life-warning reason.
                    if (entry.ID == 0xC2)
                    {
                        continue;
                    }

                    if (entry.ThresholdValue != 0 && entry.CurrentValue < entry.ThresholdValue)
                    {
                        AppendAttributeBelowThresholdReason(builder, textProvider, profile, entry);
                    }

                    continue;
                }

                if (StorageHealthUtilities.IsHddThresholdMonitoredAttribute(entry.ID)
                 && entry.ThresholdValue != 0
                 && entry.CurrentValue < entry.ThresholdValue)
                {
                    AppendAttributeBelowThresholdReason(builder, textProvider, profile, entry);
                }

                if (StorageHealthUtilities.IsHddSectorCautionAttribute(entry.ID))
                {
                    // Pending, reallocated, and uncorrectable sectors are actionable even before
                    // the normalized value crosses the vendor threshold.
                    var raw = entry.GetRawUInt32();

                    if (raw != 0 && raw != uint.MaxValue)
                    {
                        AppendAttributeRawValueReason(builder, textProvider, profile, entry, raw);
                    }
                }
            }

            AppendLifeReason(builder, textProvider, SmartAttributeSummaryReader.GetHealth(device));

            return builder.Length == 0 ? null : builder.ToString();
        }

        /// <summary>
        /// Processes append NVMe critical warning reasons for the storage health status reason component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <param name="criticalWarningValue">The critical warning value used by the operation.</param>
        private static void AppendNvmeCriticalWarningReasons(StringBuilder builder, ILocalizedTextProvider textProvider, int criticalWarningValue)
        {
            // Each NVMe critical-warning bit represents an independent condition. Report every active bit rather than
            // stopping at the first one so simultaneous media, temperature, and backup failures remain visible.
            if ((criticalWarningValue & 0x01) != 0)
            {
                AppendLine(builder, GetText(textProvider, StorageHealthStatusReasonTextKeys.NvmeAvailableSpareBelowThreshold));
            }

            if ((criticalWarningValue & 0x02) != 0)
            {
                AppendLine(builder, GetText(textProvider, StorageHealthStatusReasonTextKeys.NvmeTemperatureError));
            }

            if ((criticalWarningValue & 0x04) != 0)
            {
                AppendLine(builder, GetText(textProvider, StorageHealthStatusReasonTextKeys.NvmeSubsystemReliabilityDegraded));
            }

            if ((criticalWarningValue & 0x08) != 0)
            {
                AppendLine(builder, GetText(textProvider, StorageHealthStatusReasonTextKeys.NvmeReadOnlyMode));
            }

            if ((criticalWarningValue & 0x10) != 0)
            {
                AppendLine(builder, GetText(textProvider, StorageHealthStatusReasonTextKeys.NvmeVolatileMemoryBackupFailed));
            }

            if ((criticalWarningValue & 0x20) != 0)
            {
                AppendLine(builder, GetText(textProvider, StorageHealthStatusReasonTextKeys.NvmePersistentMemoryReadOnly));
            }
        }

        /// <summary>
        /// Processes append attribute below threshold reason for the storage health status reason component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="entry">The entry used by the operation.</param>
        private static void AppendAttributeBelowThresholdReason(StringBuilder builder, ILocalizedTextProvider textProvider, SmartAttributeProfile profile, SmartAttributeEntry entry)
        {
            var attributeName = GetAttributeName(profile, textProvider, entry);

            var formatted = Format(
                textProvider,
                StorageHealthStatusReasonTextKeys.AttributeBelowThreshold,
                entry.ID.ToString("X2", CultureInfo.InvariantCulture),
                attributeName,
                entry.CurrentValue,
                entry.ThresholdValue);

            AppendLine(builder, formatted);
        }

        /// <summary>
        /// Processes append attribute raw value reason for the storage health status reason component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="entry">The entry used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void AppendAttributeRawValueReason(StringBuilder builder, ILocalizedTextProvider textProvider, SmartAttributeProfile profile, SmartAttributeEntry entry, uint rawValue)
        {
            var attributeName = GetAttributeName(profile, textProvider, entry);

            var formatted = Format(
                textProvider,
                StorageHealthStatusReasonTextKeys.AttributeRawValueNonZero,
                entry.ID.ToString("X2", CultureInfo.InvariantCulture),
                attributeName,
                rawValue);

            AppendLine(builder, formatted);
        }

        /// <summary>
        /// Processes append life reason for the storage health status reason component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <param name="life">The life used by the operation.</param>
        private static void AppendLifeReason(StringBuilder builder, ILocalizedTextProvider textProvider, int? life)
        {
            // Good and unavailable life estimates do not need explanatory text; only degraded bands contribute a reason.
            string reasonKey;

            switch (StorageHealthUtilities.GetLifeHealthLevel(life))
            {
                case StorageLifeHealthLevel.Bad:
                {
                    reasonKey = StorageHealthStatusReasonTextKeys.RemainingLifeCritical;
                } break;
                case StorageLifeHealthLevel.Warning:
                {
                    reasonKey = StorageHealthStatusReasonTextKeys.RemainingLifeVeryLow;
                } break;
                case StorageLifeHealthLevel.Caution:
                {
                    reasonKey = StorageHealthStatusReasonTextKeys.RemainingLifeLow;
                } break;
                default:
                    return;
            }

            AppendLine(builder, Format(textProvider, reasonKey, life.GetValueOrDefault()));
        }

        /// <summary>
        /// Retrieves attribute name.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <param name="entry">The entry used by the operation.</param>
        /// <returns>The requested attribute name.</returns>
        private static string GetAttributeName(SmartAttributeProfile profile, ILocalizedTextProvider textProvider, SmartAttributeEntry entry)
        {
            if (entry == null)
            {
                return null;
            }

            var name = SmartAttributeCatalog.GetDisplayName(profile, entry.ID, textProvider);

            name = StringUtilities.TrimNullPadding(name);

            return string.IsNullOrWhiteSpace(name)
                 ? SmartAttributeCatalog.BuildUnknownAttributeName(entry.ID)
                 : name;
        }

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <param name="reasonKey">The reason key used by the operation.</param>
        /// <returns>The requested text.</returns>
        private static string GetText(ILocalizedTextProvider textProvider, string reasonKey)
        {
            if (textProvider == null || string.IsNullOrWhiteSpace(reasonKey))
            {
                return null;
            }

            return StringUtilities.TrimNullPadding(textProvider.GetText(reasonKey));
        }

        /// <summary>
        /// Processes format for the storage health status reason component.
        /// </summary>
        /// <param name="textProvider">The text provider used by the operation.</param>
        /// <param name="reasonKey">The reason key used by the operation.</param>
        /// <param name="arguments">The arguments used by the operation.</param>
        /// <returns>The value produced by format.</returns>
        private static string Format(ILocalizedTextProvider textProvider, string reasonKey, params object[] arguments)
        {
            var format = GetText(textProvider, reasonKey);

            if (string.IsNullOrWhiteSpace(format))
            {
                return null;
            }

            return string.Format(CultureInfo.InvariantCulture, format, arguments);
        }

        /// <summary>
        /// Processes append line for the storage health status reason component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="value">The value to use for append line.</param>
        private static void AppendLine(StringBuilder builder, string value)
        {
            value = StringUtilities.TrimNullPadding(value);

            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (builder.Length > 0)
            {
                builder.AppendLine();
            }

            builder.Append(value);
        }

        #endregion
    }
}
