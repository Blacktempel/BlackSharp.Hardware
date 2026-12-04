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
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Creates storage hardware information instances from the available platform data.
    /// </summary>
    internal static class StorageHardwareInformationFactory
    {
        #region Fields

        /// <summary>
        /// Defines the fixed category value used by this component.
        /// </summary>
        private const string Category = "";

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the storage hardware information component.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The create entries.</returns>
        public static IReadOnlyList<IHardwareInformation> Create(string hardwareID, StorageDevice device)
        {
            if (device == null)
            {
                return Array.Empty<IHardwareInformation>();
            }

            var root        = HardwareIDUtilities.CreatePrefix(hardwareID, HardwareIDSegments.Information);
            var information = new List<IHardwareInformation>();

            AddText(
                information,
                root,
                HardwareTextKey.SerialNumber,
                device.SerialNumber,
                HardwareInformationKind.Identifier);
            AddText(
                information,
                root,
                HardwareTextKey.FirmwareVersion,
                device.ProductRevision,
                HardwareInformationKind.Version);
            AddText(information, root, HardwareTextKey.Interface, CreateInterfaceName(device));

            AddCapacity(information, root, device.DiskSizeBytes);

            AddTemperature(information, root, HardwareTextKey.WarningTemperature, device.TemperatureWarning);
            AddTemperature(information, root, HardwareTextKey.CriticalTemperature, device.TemperatureCritical);

            return information.ToArray();
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds capacity.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="bytes">The bytes used by the operation.</param>
        private static void AddCapacity(ICollection<IHardwareInformation> target, string root, ulong? bytes)
        {
            if (!bytes.HasValue)
            {
                return;
            }

            var gigabytes = DataUnitConverter.ToGigaByte(bytes.Value, DataUnit.Byte);
            var rawValue = gigabytes.ToString("0.##", CultureInfo.InvariantCulture);

            target.Add(new HardwareInformation(
                root + HardwareTextKey.Capacity,
                HardwareTextTranslation.GetText(HardwareTextKey.Capacity),
                Category,
                HardwareInformationKind.Number,
                rawValue + " " + HardwareUnits.Gigabytes,
                rawValue));
        }

        /// <summary>
        /// Adds temperature.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="value">The value to use for add temperature.</param>
        private static void AddTemperature(
            ICollection<IHardwareInformation> target,
            string root,
            HardwareTextKey nameKey,
            int? value)
        {
            if (!value.HasValue)
            {
                return;
            }

            var rawValue = value.Value.ToString(CultureInfo.InvariantCulture);

            target.Add(new HardwareInformation(
                root + nameKey,
                HardwareTextTranslation.GetText(nameKey),
                Category,
                HardwareInformationKind.Number,
                rawValue + " " + HardwareUnits.Celsius,
                rawValue));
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
            ICollection<IHardwareInformation> target,
            string root,
            HardwareTextKey nameKey,
            string value,
            HardwareInformationKind kind = HardwareInformationKind.Text)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            target.Add(new HardwareInformation(root + nameKey, HardwareTextTranslation.GetText(nameKey), Category, kind, value));
        }

        /// <summary>
        /// Creates interface name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>A new interface name instance.</returns>
        private static string CreateInterfaceName(StorageDevice device)
        {
            var values = new List<string>();

            if (!string.IsNullOrWhiteSpace(device.SdProtocolName))
            {
                values.Add(device.SdProtocolName);
            }

            if (device.TransportKind != StorageTransportKind.Unknown)
            {
                values.Add(device.TransportKind.ToString());
            }

            if (device.BusType != StorageBusType.Unknown)
            {
                values.Add(device.BusType.ToString());
            }

            return string.Join(" / ", values.Distinct(StringComparer.OrdinalIgnoreCase));
        }

        #endregion
    }
}
