// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Network.Localization;
using BlackSharp.Hardware.Network.Models;
using System.Globalization;

namespace BlackSharp.Hardware.Network.Reporting
{
    /// <summary>
    /// Creates network information instances from the available platform data.
    /// </summary>
    internal static class NetworkInformationFactory
    {
        #region Public

        /// <summary>
        /// Processes create for the network information component.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>The create entries.</returns>
        public static IReadOnlyList<IHardwareInformation> Create(string hardwareID, NetworkInterfaceSnapshot snapshot)
        {
            var information = new List<IHardwareInformation>();

            // Adapter identity is kept separate from volatile connection state in the report.
            AddText(information, hardwareID, NetworkTextKey.InterfaceID, NetworkTextKey.CategoryAdapter, snapshot.ID         );
            AddText(information, hardwareID, NetworkTextKey.Description, NetworkTextKey.CategoryAdapter, snapshot.Description);

            AddText(
                information,
                hardwareID,
                NetworkTextKey.InterfaceType,
                NetworkTextKey.CategoryAdapter,
                NetworkValueFormatter.FormatInterfaceType(snapshot.InterfaceType, true),
                snapshot.InterfaceType.ToString("D"));

            AddBoolean(information, hardwareID, NetworkTextKey.VirtualInterface, NetworkTextKey.CategoryAdapter, snapshot.IsVirtual);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.HiddenOrFilterInterface,
                NetworkTextKey.CategoryAdapter,
                snapshot.IsHiddenOrFilterInterface);

            AddText(information, hardwareID, NetworkTextKey.VendorID, NetworkTextKey.CategoryAdapter, snapshot.VendorID);
            AddText(information, hardwareID, NetworkTextKey.DeviceID, NetworkTextKey.CategoryAdapter, snapshot.DeviceID);

            AddText(
                information,
                hardwareID,
                NetworkTextKey.SubsystemVendorID,
                NetworkTextKey.CategoryAdapter,
                snapshot.SubsystemVendorID);

            AddText(
                information,
                hardwareID,
                NetworkTextKey.SubsystemDeviceID,
                NetworkTextKey.CategoryAdapter,
                snapshot.SubsystemDeviceID);

            AddText(information, hardwareID, NetworkTextKey.BusAddress, NetworkTextKey.CategoryAdapter, snapshot.BusAddress);

            // Connection metadata describes the link state and interface capabilities.
            AddText(
                information,
                hardwareID,
                NetworkTextKey.OperationalStatus,
                NetworkTextKey.CategoryConnection,
                NetworkValueFormatter.FormatOperationalStatus(snapshot.OperationalStatus, true),
                snapshot.OperationalStatus.ToString("D"));

            AddInteger(information, hardwareID, NetworkTextKey.MTU, NetworkTextKey.CategoryConnection, snapshot.MTU, HardwareUnits.Bytes);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.ReceiveOnly,
                NetworkTextKey.CategoryConnection,
                snapshot.IsReceiveOnly);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.MulticastSupported,
                NetworkTextKey.CategoryConnection,
                snapshot.SupportsMulticast);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.IPv4Supported,
                NetworkTextKey.CategoryConnection,
                snapshot.SupportsIPv4);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.IPv6Supported,
                NetworkTextKey.CategoryConnection,
                snapshot.SupportsIPv6);

            AddText(
                information,
                hardwareID,
                NetworkTextKey.ReceiveBufferSize,
                NetworkTextKey.CategoryConnection,
                NetworkValueFormatter.FormatBufferSize(
                    snapshot.ReceiveBufferSize,
                    snapshot.BufferSizeUnit,
                    true),
                FormatRaw(snapshot.ReceiveBufferSize));

            AddText(
                information,
                hardwareID,
                NetworkTextKey.TransmitBufferSize,
                NetworkTextKey.CategoryConnection,
                NetworkValueFormatter.FormatBufferSize(
                    snapshot.TransmitBufferSize,
                    snapshot.BufferSizeUnit,
                    true),
                FormatRaw(snapshot.TransmitBufferSize));

            // Addressing values are lists because one interface can own multiple addresses of
            // the same kind at the same time.
            AddStringList(
                information,
                hardwareID,
                NetworkTextKey.MACAddresses,
                NetworkTextKey.CategoryAddressing,
                snapshot.MACAddresses);

            AddIPAddresses(information, hardwareID, snapshot.IPAddresses);

            AddStringList(
                information,
                hardwareID,
                NetworkTextKey.GatewayAddresses,
                NetworkTextKey.CategoryAddressing,
                snapshot.GatewayAddresses);

            AddStringList(
                information,
                hardwareID,
                NetworkTextKey.DNSAddresses,
                NetworkTextKey.CategoryAddressing,
                snapshot.DNSAddresses);

            AddStringList(
                information,
                hardwareID,
                NetworkTextKey.DHCPServerAddresses,
                NetworkTextKey.CategoryAddressing,
                snapshot.DHCPServerAddresses);

            AddText(information, hardwareID, NetworkTextKey.DNSSuffix, NetworkTextKey.CategoryAddressing, snapshot.DNSSuffix);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.DHCPEnabled,
                NetworkTextKey.CategoryAddressing,
                snapshot.IsDHCPEnabled);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.DNSEnabled,
                NetworkTextKey.CategoryAddressing,
                snapshot.IsDNSEnabled);

            AddBoolean(
                information,
                hardwareID,
                NetworkTextKey.DynamicDNSEnabled,
                NetworkTextKey.CategoryAddressing,
                snapshot.IsDynamicDNSEnabled);

            // Driver metadata is platform-provided and can legitimately remain unavailable.
            AddText(information, hardwareID, NetworkTextKey.PnPDeviceID  , NetworkTextKey.Driver, snapshot.PnPDeviceID  );
            AddText(information, hardwareID, NetworkTextKey.Driver       , NetworkTextKey.Driver, snapshot.DriverName   );
            AddText(information, hardwareID, NetworkTextKey.DriverVersion, NetworkTextKey.Driver, snapshot.DriverVersion);
            AddText(information, hardwareID, NetworkTextKey.DriverDate   , NetworkTextKey.Driver, snapshot.DriverDate   );

            AddText(
                information,
                hardwareID,
                NetworkTextKey.NetworkNameSSID,
                NetworkTextKey.CategoryWireless,
                snapshot.WirelessNetworkName);

            return Array.AsReadOnly(information.ToArray());
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds IP addresses.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="addresses">The addresses used by the operation.</param>
        private static void AddIPAddresses(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            IReadOnlyList<NetworkAddressInfo> addresses)
        {
            addresses ??= Array.Empty<NetworkAddressInfo>();

            var informationID = HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, "IPAddresses");

            // Drop incomplete address records before assigning deterministic child IDs in display order.
            var children      = addresses
                .Where(address => address != null && !string.IsNullOrWhiteSpace(address.Address))
                .Select((address, index) =>
                {
                    var details = address.AddressFamily.ToString();

                    // Keep family, prefix and subnet mask together so support output retains routing context.
                    if (address.PrefixLength.HasValue)
                    {
                        details += " /" + address.PrefixLength.Value.ToString(CultureInfo.InvariantCulture);
                    }

                    if (!string.IsNullOrWhiteSpace(address.SubnetMask))
                    {
                        details += " (" + address.SubnetMask + ")";
                    }

                    return (IHardwareInformation)new HardwareInformation(
                        HardwareIDUtilities.CombineSegments(informationID, (index + 1).ToString("D3", CultureInfo.InvariantCulture)),
                        address.Address,
                        NetworkTextTranslation.GetText(NetworkTextKey.CategoryAddressing),
                        HardwareInformationKind.Text,
                        details);
                })
                .ToArray();

            information.Add(
                new HardwareInformation(
                    informationID,
                    NetworkTextTranslation.GetText(NetworkTextKey.IPAddresses),
                    NetworkTextTranslation.GetText(NetworkTextKey.CategoryAddressing),
                    children,
                    FormatCount(children.Length, NetworkTextKey.AddressSingular, NetworkTextKey.AddressPlural)));
        }

        /// <summary>
        /// Adds string list.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="values">The values used by the operation.</param>
        private static void AddStringList(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            NetworkTextKey nameKey,
            NetworkTextKey categoryKey,
            IReadOnlyList<string> values)
        {
            values ??= Array.Empty<string>();

            var informationID = HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, nameKey.ToString());
            var name          = NetworkTextTranslation.GetText(nameKey);
            var category      = NetworkTextTranslation.GetText(categoryKey);
            var children      = values
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select((value, index) =>
                    (IHardwareInformation)new HardwareInformation(
                        HardwareIDUtilities.CombineSegments(informationID, (index + 1).ToString("D3", CultureInfo.InvariantCulture)),
                        value,
                        category,
                        HardwareInformationKind.Text,
                        value))
                .ToArray();

            information.Add(
                new HardwareInformation(
                    informationID,
                    name,
                    category,
                    children,
                    FormatCount(children.Length, NetworkTextKey.ValueSingular, NetworkTextKey.ValuePlural)));
        }

        /// <summary>
        /// Adds text.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add text.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void AddText(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            NetworkTextKey nameKey,
            NetworkTextKey categoryKey,
            string value,
            string rawValue = "")
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            information.Add(
                new HardwareInformation(
                    HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, nameKey.ToString()),
                    NetworkTextTranslation.GetText(nameKey),
                    NetworkTextTranslation.GetText(categoryKey),
                    HardwareInformationKind.Text,
                    value,
                    rawValue));
        }

        /// <summary>
        /// Adds boolean.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add boolean.</param>
        private static void AddBoolean(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            NetworkTextKey nameKey,
            NetworkTextKey categoryKey,
            bool value)
        {
            information.Add(
                new HardwareInformation(
                    HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, nameKey.ToString()),
                    NetworkTextTranslation.GetText(nameKey),
                    NetworkTextTranslation.GetText(categoryKey),
                    HardwareInformationKind.Boolean,
                    HardwareTextTranslation.GetBoolean(value),
                    value.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// Adds integer.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add integer.</param>
        /// <param name="unit">The unit used by the operation.</param>
        private static void AddInteger(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            NetworkTextKey nameKey,
            NetworkTextKey categoryKey,
            int? value,
            string unit)
        {
            if (!value.HasValue)
            {
                return;
            }

            var rawValue = value.Value.ToString(CultureInfo.InvariantCulture);

            information.Add(
                new HardwareInformation(
                    HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, nameKey.ToString()),
                    NetworkTextTranslation.GetText(nameKey),
                    NetworkTextTranslation.GetText(categoryKey),
                    HardwareInformationKind.Integer,
                    rawValue + (string.IsNullOrWhiteSpace(unit) ? string.Empty : " " + unit),
                    rawValue));
        }

        /// <summary>
        /// Formats raw.
        /// </summary>
        /// <param name="value">The value to use for format raw.</param>
        /// <returns>The formatted raw text.</returns>
        private static string FormatRaw(long? value)
        {
            return value.HasValue
                 ? value.Value.ToString(CultureInfo.InvariantCulture)
                 : string.Empty;
        }

        /// <summary>
        /// Formats count.
        /// </summary>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="singularKey">The singular key used by the operation.</param>
        /// <param name="pluralKey">The plural key used by the operation.</param>
        /// <returns>The formatted count text.</returns>
        private static string FormatCount(int count, NetworkTextKey singularKey, NetworkTextKey pluralKey)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " "
                 + NetworkTextTranslation.GetText(count == 1 ? singularKey : pluralKey);
        }

        #endregion
    }
}
