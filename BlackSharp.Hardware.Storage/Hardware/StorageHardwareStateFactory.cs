// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Extensions;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Smart;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Creates storage hardware state instances from the available platform data.
    /// </summary>
    internal static class StorageHardwareStateFactory
    {
        #region Public

        /// <summary>
        /// Processes create for the storage hardware state component.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The create entries.</returns>
        public static IReadOnlyList<IHardwareState> Create(string hardwareID, StorageDevice device)
        {
            if (device == null)
            {
                return Array.Empty<IHardwareState>();
            }

            var root  = HardwareIDUtilities.CreatePrefix(hardwareID, "State");
            var state = new List<IHardwareState>();

            var healthStatus = device.HealthStatus;

            state.Add(new HardwareState(
                root + HardwareTextKey.HealthStatus,
                HardwareTextTranslation.GetText(HardwareTextKey.HealthStatus),
                HardwareStateKind.Enumeration,
                FormatHealthStatus(healthStatus),
                healthStatus?.ToString() ?? string.Empty));

            AddText(state, root, HardwareTextKey.HealthDetails, device.HealthStatusReason);

            AddNumber(state, root, nameof(StorageDevice.PowerOnHours), HardwareTextKey.PowerOnTime, device.PowerOnHours, HardwareUnits.Hours);
            AddUsageValidation(state, root, device.UsageValidation);
            AddAuthenticityValidation(state, root, device.AuthenticityValidation);

            AddPartitions(state, root, device.Partitions);

            AddSmartAttributes(state, root, device.SmartAttributes);

            return state.ToArray();
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds the authenticity assessment and the identity fields it compared.
        /// </summary>
        /// <param name="target">The destination state collection.</param>
        /// <param name="root">The drive's state ID prefix.</param>
        /// <param name="validation">The available identity evidence.</param>
        private static void AddAuthenticityValidation(ICollection<IHardwareState> target, string root, StorageAuthenticityValidation validation)
        {
            if (validation == null)
            {
                return;
            }

            var status = validation.Status;
            var key    = status switch
            {
                StorageAuthenticityStatus.KnownFirmware      => HardwareTextKey.AuthenticityValidationKnownFirmware,
                StorageAuthenticityStatus.IdentityMismatch   => HardwareTextKey.AuthenticityValidationIdentityMismatch,
                StorageAuthenticityStatus.ControllerMismatch => HardwareTextKey.AuthenticityValidationControllerMismatch,
                StorageAuthenticityStatus.NoDiscrepancy      => HardwareTextKey.AuthenticityValidationNoDiscrepancy,
                _                                            => HardwareTextKey.AuthenticityValidationUnavailable,
            };

            var text           = HardwareTextTranslation.GetText(key);
            var vendor         = FormatVendorID(validation.ControllerVendorID);
            var expectedVendor = FormatVendorID(validation.ExpectedControllerVendorID);

            if (status.IsWarning())
            {
                var lines = new List<string> { text };

                AddAuthenticityLine(lines, HardwareTextKey.AuthenticityReportedSerial          , validation.ReportedSerial  );
                AddAuthenticityLine(lines, HardwareTextKey.AuthenticityFarmSerial              , validation.FarmSerial      );
                AddAuthenticityLine(lines, HardwareTextKey.AuthenticityReportedFirmware        , validation.ReportedFirmware);
                AddAuthenticityLine(lines, HardwareTextKey.AuthenticityFarmFirmware            , validation.FarmFirmware    );
                AddAuthenticityLine(lines, HardwareTextKey.AuthenticityControllerVendor        , vendor                     );
                AddAuthenticityLine(lines, HardwareTextKey.AuthenticityExpectedControllerVendor, expectedVendor             );

                text = string.Join(Environment.NewLine, lines);
            }

            target.Add(new HardwareState(
                root + HardwareTextKey.AuthenticityValidation,
                HardwareTextTranslation.GetText(HardwareTextKey.AuthenticityValidation),
                HardwareStateKind.Enumeration,
                text,
                status.ToRawValue()));

            AddText(target, root, HardwareTextKey.AuthenticityReportedSerial          , validation.ReportedSerial  );
            AddText(target, root, HardwareTextKey.AuthenticityFarmSerial              , validation.FarmSerial      );
            AddText(target, root, HardwareTextKey.AuthenticityReportedFirmware        , validation.ReportedFirmware);
            AddText(target, root, HardwareTextKey.AuthenticityFarmFirmware            , validation.FarmFirmware    );
            AddText(target, root, HardwareTextKey.AuthenticityControllerVendor        , vendor                     );
            AddText(target, root, HardwareTextKey.AuthenticityExpectedControllerVendor, expectedVendor             );
        }

        /// <summary>
        /// Appends a labeled identity value to the authenticity explanation.
        /// </summary>
        /// <param name="lines">The lines of the explanation.</param>
        /// <param name="key">The localization key for the identity field.</param>
        /// <param name="value">The identity value, if available.</param>
        private static void AddAuthenticityLine(ICollection<string> lines, HardwareTextKey key, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                lines.Add(HardwareTextTranslation.GetText(key) + ": " + value);
            }
        }

        /// <summary>
        /// Formats a PCI vendor ID as four hexadecimal digits.
        /// </summary>
        /// <param name="value">The vendor ID, if available.</param>
        /// <returns>The formatted ID, or <see langword="null"/>.</returns>
        private static string FormatVendorID(ushort? value)
        {
            return value.HasValue ? "0x" + value.Value.ToString("X4", CultureInfo.InvariantCulture) : null;
        }

        /// <summary>
        /// Adds the reliability log result and the counters used in its comparison.
        /// </summary>
        /// <param name="target">The destination state collection.</param>
        /// <param name="root">The drive's state ID prefix.</param>
        /// <param name="usage">The result of the latest available log comparison.</param>
        private static void AddUsageValidation(ICollection<IHardwareState> target, string root, StorageUsageValidation usage)
        {
            if (usage == null)
            {
                return;
            }

            var status = !usage.CanCompare
                ? HardwareTextKey.UsageValidationUnavailable
                : usage.HasDiscrepancy ? HardwareTextKey.UsageValidationDiscrepancy : HardwareTextKey.UsageValidationNoDiscrepancy;

            var text = HardwareTextTranslation.GetText(status);

            if (usage.HasDiscrepancy)
            {
                var lines = new List<string> { text };

                AddUsageCounterLine(lines, HardwareTextKey.UsageValidationBaseline  , usage.StandardPowerOnHours);
                AddUsageCounterLine(lines, HardwareTextKey.UsageValidationFarm      , usage.FarmPowerOnHours);
                AddUsageCounterLine(lines, HardwareTextKey.UsageValidationStatistics, usage.DeviceStatisticsPowerOnHours);

                text = string.Join(Environment.NewLine, lines);
            }

            target.Add(new HardwareState(
                root + HardwareTextKey.UsageValidation,
                HardwareTextTranslation.GetText(HardwareTextKey.UsageValidation),
                HardwareStateKind.Enumeration,
                text,
                status.ToString()));

            AddNumber(target, root, nameof(usage.StandardPowerOnHours        ), HardwareTextKey.UsageValidationBaseline  , usage.StandardPowerOnHours        , HardwareUnits.Hours);
            AddNumber(target, root, nameof(usage.FarmPowerOnHours            ), HardwareTextKey.UsageValidationFarm      , usage.FarmPowerOnHours            , HardwareUnits.Hours);
            AddNumber(target, root, nameof(usage.DeviceStatisticsPowerOnHours), HardwareTextKey.UsageValidationStatistics, usage.DeviceStatisticsPowerOnHours, HardwareUnits.Hours);
        }

        /// <summary>
        /// Adds a labeled operating-hour counter to the discrepancy explanation.
        /// </summary>
        /// <param name="lines">The lines of the explanation.</param>
        /// <param name="key">The label of the source counter.</param>
        /// <param name="hours">The operating hours reported by the source.</param>
        private static void AddUsageCounterLine(ICollection<string> lines, HardwareTextKey key, ulong? hours)
        {
            if (hours.HasValue)
            {
                lines.Add(HardwareTextTranslation.GetText(key) + ": "
                    + hours.Value.ToString(CultureInfo.InvariantCulture) + " "
                    + HardwareUnits.Hours);
            }
        }

        /// <summary>
        /// Adds byte size.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="bytes">The bytes used by the operation.</param>
        private static void AddByteSize(ICollection<IHardwareState> target, string root, HardwareTextKey nameKey, ulong bytes)
        {
            var gigabytes = DataUnitConverter.ToGigaByte(bytes, DataUnit.Byte);
            var rawValue  = gigabytes.ToString("0.##", CultureInfo.InvariantCulture);

            target.Add(new HardwareState(
                root + nameKey,
                HardwareTextTranslation.GetText(nameKey),
                HardwareStateKind.Number,
                rawValue + " " + HardwareUnits.Gigabytes,
                rawValue));
        }

        /// <summary>
        /// Adds number.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="value">The value to use for add number.</param>
        /// <param name="unit">The unit used by the operation.</param>
        private static void AddNumber(
            ICollection<IHardwareState> target,
            string root,
            string key,
            HardwareTextKey nameKey,
            ulong? value,
            string unit)
        {
            if (!value.HasValue)
            {
                return;
            }

            var rawValue = value.Value.ToString(CultureInfo.InvariantCulture);

            target.Add(new HardwareState(
                root + key,
                HardwareTextTranslation.GetText(nameKey),
                HardwareStateKind.Number,
                rawValue + " " + unit,
                rawValue));
        }

        /// <summary>
        /// Adds partitions.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="partitions">The partitions used by the operation.</param>
        private static void AddPartitions(
            ICollection<IHardwareState> target,
            string root,
            IReadOnlyList<StoragePartitionInfo> partitions)
        {
            var items =
                (partitions ?? Array.Empty<StoragePartitionInfo>())
                    .Where(partition => partition != null)
                    .OrderBy(partition => partition.PartitionNumber)
                    .Select(partition => CreatePartitionState(root, partition))
                    .ToArray();

            if (items.Length == 0)
            {
                return;
            }

            target.Add(new HardwareState(
                root + HardwareTextKey.Partitions,
                HardwareTextTranslation.GetText(HardwareTextKey.Partitions),
                items,
                items.Length.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// Adds SMART attributes.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="attributes">The attributes used by the operation.</param>
        private static void AddSmartAttributes(
            ICollection<IHardwareState> target,
            string root,
            IReadOnlyList<SmartAttributeEntry> attributes)
        {
            var items =
                (attributes ?? Array.Empty<SmartAttributeEntry>())
                    .Where(attribute => attribute != null)
                    .OrderBy(attribute => attribute.ID)
                    .Select(attribute =>
                    {
                        var value = attribute.RawValue.ToString(CultureInfo.InvariantCulture);

                        return (IHardwareState)new HardwareState(
                            root + HardwareIDUtilities.CombineSegments(HardwareTextKey.SmartAttributes.ToString(), attribute.ID.ToString("X2", CultureInfo.InvariantCulture)),
                            attribute.GetDisplayName(),
                            HardwareStateKind.Number,
                            value);
                    })
                    .ToArray();

            if (items.Length == 0)
            {
                return;
            }

            target.Add(new HardwareState(
                root + HardwareTextKey.SmartAttributes,
                HardwareTextTranslation.GetText(HardwareTextKey.SmartAttributes),
                items,
                items.Length.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// Adds text.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="value">The value to use for add text.</param>
        /// <param name="kind">The kind used by the operation.</param>
        private static void AddText(
            ICollection<IHardwareState> target,
            string root,
            HardwareTextKey nameKey,
            string value,
            HardwareStateKind kind = HardwareStateKind.Text)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            target.Add(new HardwareState(root + nameKey, HardwareTextTranslation.GetText(nameKey), kind, value));
        }

        /// <summary>
        /// Creates partition state.
        /// </summary>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="partition">The partition used by the operation.</param>
        /// <returns>A new partition state instance.</returns>
        private static IHardwareState CreatePartitionState(string root, StoragePartitionInfo partition)
        {
            var partitionRoot = root + HardwareIDUtilities.CreatePrefix(HardwareTextKey.Partitions.ToString(), partition.PartitionNumber.ToString(CultureInfo.InvariantCulture));
            var details       = new List<IHardwareState>();

            if (partition.DriveLetter.HasValue)
            {
                AddText(
                    details,
                    partitionRoot,
                    HardwareTextKey.DriveLetter,
                    partition.DriveLetter.Value + ":",
                    HardwareStateKind.Identifier);
            }

            if (partition.PartitionLength > 0)
            {
                AddByteSize(details, partitionRoot, HardwareTextKey.Capacity, (ulong)partition.PartitionLength);
            }

            if (partition.AvailableFreeSpaceBytes.HasValue)
            {
                AddByteSize(details, partitionRoot, HardwareTextKey.FreeSpace, partition.AvailableFreeSpaceBytes.Value);
            }

            return new HardwareState(
                partitionRoot.TrimEnd(HardwareIDUtilities.SeparatorCharacter),
                HardwareTextTranslation.GetText(HardwareTextKey.Partition)
                    + " "
                    + partition.PartitionNumber.ToString(CultureInfo.InvariantCulture),
                details);
        }

        /// <summary>
        /// Gets the localized SMART health status text.
        /// </summary>
        /// <param name="status">The reported SMART health status, if available.</param>
        /// <returns>The translated health status or unknown label.</returns>
        private static string FormatHealthStatus(StorageHealthStatus? status)
        {
            switch (status)
            {
                case StorageHealthStatus.Good:
                    return HardwareTextTranslation.GetText(HardwareTextKey.Good);
                case StorageHealthStatus.Caution:
                    return HardwareTextTranslation.GetText(HardwareTextKey.Caution);
                case StorageHealthStatus.Warning:
                    return HardwareTextTranslation.GetText(HardwareTextKey.Warning);
                case StorageHealthStatus.Bad:
                    return HardwareTextTranslation.GetText(HardwareTextKey.Bad);
                default:
                    return HardwareTextTranslation.GetText(HardwareTextKey.Unknown);
            }
        }

        #endregion
    }
}
