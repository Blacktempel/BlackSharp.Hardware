// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Network.Localization;
using BlackSharp.Hardware.Network.Models;
using System.Globalization;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Reporting
{
    /// <summary>
    /// Provides the network value formatter implementation used by the hardware monitoring system.
    /// </summary>
    internal static class NetworkValueFormatter
    {
        #region Public

        /// <summary>
        /// Formats link speed.
        /// </summary>
        /// <param name="bitsPerSecond">The bits per second used by the operation.</param>
        /// <param name="localizeUnavailable">The localize unavailable used by the operation.</param>
        /// <returns>The formatted link speed text.</returns>
        public static string FormatLinkSpeed(long? bitsPerSecond, bool localizeUnavailable = false)
        {
            if (!bitsPerSecond.HasValue || bitsPerSecond.Value <= 0)
            {
                return localizeUnavailable
                     ? NetworkTextTranslation.GetText(NetworkTextKey.Unavailable)
                     : "Unavailable";
            }

            var speed    = bitsPerSecond.Value;
            var gigabits = DataUnitConverter.ToGigaBit(speed, DataUnit.Bit);
            var megabits = DataUnitConverter.ToMegaBit(speed, DataUnit.Bit);
            var kilobits = DataUnitConverter.ToKiloBit(speed, DataUnit.Bit);

            // Select the largest unit whose value is at least one to keep link speeds compact and readable.
            if (gigabits >= 1)
            {
                return gigabits.ToString("0.###", CultureInfo.InvariantCulture) + " " + HardwareUnits.GigabitsPerSecond;
            }

            if (megabits >= 1)
            {
                return megabits.ToString("0.###", CultureInfo.InvariantCulture) + " " + HardwareUnits.MegabitsPerSecond;
            }

            return kilobits.ToString("0.###", CultureInfo.InvariantCulture) + " " + HardwareUnits.KilobitsPerSecond;
        }

        /// <summary>
        /// Formats buffer size.
        /// </summary>
        /// <param name="value">The value to use for format buffer size.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The formatted buffer size text.</returns>
        public static string FormatBufferSize(long? value, NetworkBufferSizeUnit unit, bool localizeText = false)
        {
            // Buffer values can represent bytes or descriptor counts; only byte values are eligible
            // for binary size scaling.
            if (!value.HasValue || value.Value < 0)
            {
                return localizeText
                    ? NetworkTextTranslation.GetText(NetworkTextKey.Unavailable)
                    : "Unavailable";
            }

            if (unit == NetworkBufferSizeUnit.Bytes)
            {
                return FormatBytes(value.Value);
            }

            var suffix = string.Empty;

            if (unit == NetworkBufferSizeUnit.Descriptors)
            {
                if (localizeText)
                {
                    var descriptorKey = value.Value == 1
                        ? NetworkTextKey.DescriptorSingular
                        : NetworkTextKey.DescriptorPlural;

                    suffix = " " + NetworkTextTranslation.GetText(descriptorKey);
                }
                else
                {
                    suffix = value.Value == 1 ? " descriptor" : " descriptors";
                }
            }

            return value.Value.ToString(CultureInfo.InvariantCulture) + suffix;
        }

        /// <summary>
        /// Formats bytes.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <returns>The formatted bytes text.</returns>
        public static string FormatBytes(long bytes)
        {
            var gigabytes = DataUnitConverter.ToGigaByte(bytes, DataUnit.Byte);

            if (gigabytes >= 1)
            {
                return gigabytes.ToString("0.##", CultureInfo.InvariantCulture) + " " + HardwareUnits.Gigabytes;
            }

            var megabytes = DataUnitConverter.ToMegaByte(bytes, DataUnit.Byte);

            if (megabytes >= 1)
            {
                return megabytes.ToString("0.##", CultureInfo.InvariantCulture) + " " + HardwareUnits.Megabytes;
            }

            var kilobytes = DataUnitConverter.ToKiloByte(bytes, DataUnit.Byte);

            if (kilobytes >= 1)
            {
                return kilobytes.ToString("0.##", CultureInfo.InvariantCulture) + " " + HardwareUnits.Kilobytes;
            }

            return bytes.ToString(CultureInfo.InvariantCulture) + " " + HardwareUnits.Bytes;
        }

        /// <summary>
        /// Formats interface type.
        /// </summary>
        /// <param name="interfaceType">The interface type used by the operation.</param>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The formatted interface type text.</returns>
        public static string FormatInterfaceType(NetworkInterfaceType interfaceType, bool localizeText = false)
        {
            // Preserve the framework enumeration name for invariant output; localized reports map
            // known interface types to dedicated resources and fall back safely for future values.
            if (!localizeText)
            {
                return interfaceType.ToString();
            }

            // Translate only the framework values for which the application has dedicated text.
            switch (interfaceType)
            {
                case NetworkInterfaceType.AsymmetricDsl:            return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeAsymmetricDSL           );
                case NetworkInterfaceType.Atm:                      return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeATM                     );
                case NetworkInterfaceType.BasicIsdn:                return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeBasicISDN               );
                case NetworkInterfaceType.Ethernet:                 return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeEthernet                );
                case NetworkInterfaceType.Ethernet3Megabit:         return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeEthernet3Megabit        );
                case NetworkInterfaceType.FastEthernetFx:           return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeFastEthernetFX          );
                case NetworkInterfaceType.FastEthernetT:            return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeFastEthernetT           );
                case NetworkInterfaceType.Fddi:                     return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeFDDI                    );
                case NetworkInterfaceType.GenericModem:             return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeGenericModem            );
                case NetworkInterfaceType.GigabitEthernet:          return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeGigabitEthernet         );
                case NetworkInterfaceType.HighPerformanceSerialBus: return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeHighPerformanceSerialBus);
                case NetworkInterfaceType.IPOverAtm:                return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeIPOverATM               );
                case NetworkInterfaceType.Isdn:                     return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeISDN                    );
                case NetworkInterfaceType.Loopback:                 return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeLoopback                );
                case NetworkInterfaceType.MultiRateSymmetricDsl:    return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeMultiRateSymmetricDSL   );
                case NetworkInterfaceType.Ppp:                      return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypePPP                     );
                case NetworkInterfaceType.PrimaryIsdn:              return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypePrimaryISDN             );
                case NetworkInterfaceType.RateAdaptDsl:             return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeRateAdaptDSL            );
                case NetworkInterfaceType.Slip:                     return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeSLIP                    );
                case NetworkInterfaceType.SymmetricDsl:             return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeSymmetricDSL            );
                case NetworkInterfaceType.TokenRing:                return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeTokenRing               );
                case NetworkInterfaceType.Tunnel:                   return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeTunnel                  );
                case NetworkInterfaceType.VeryHighSpeedDsl:         return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeVeryHighSpeedDSL        );
                case NetworkInterfaceType.Wireless80211:            return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeWireless80211           );
                case NetworkInterfaceType.Wman:                     return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeWMAN                    );
                case NetworkInterfaceType.Wwanpp:                   return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeWWANPP                  );
                case NetworkInterfaceType.Wwanpp2:                  return NetworkTextTranslation.GetText(NetworkTextKey.InterfaceTypeWWANPP2                 );
                default:                                            return NetworkTextTranslation.GetText(NetworkTextKey.Unknown                              );
            }
        }

        /// <summary>
        /// Formats operational status.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The formatted operational status text.</returns>
        public static string FormatOperationalStatus(OperationalStatus status, bool localizeText = false)
        {
            // Preserve the framework enumeration name for invariant output; localized reports map
            // known statuses to dedicated resources and fall back safely for future values.
            if (!localizeText)
            {
                return status.ToString();
            }

            switch (status)
            {
                case OperationalStatus.Dormant:        return NetworkTextTranslation.GetText(NetworkTextKey.OperationalStatusDormant       );
                case OperationalStatus.Down:           return NetworkTextTranslation.GetText(NetworkTextKey.OperationalStatusDown          );
                case OperationalStatus.LowerLayerDown: return NetworkTextTranslation.GetText(NetworkTextKey.OperationalStatusLowerLayerDown);
                case OperationalStatus.NotPresent:     return NetworkTextTranslation.GetText(NetworkTextKey.OperationalStatusNotPresent    );
                case OperationalStatus.Testing:        return NetworkTextTranslation.GetText(NetworkTextKey.OperationalStatusTesting       );
                case OperationalStatus.Up:             return NetworkTextTranslation.GetText(NetworkTextKey.OperationalStatusUp            );
                default:                               return NetworkTextTranslation.GetText(NetworkTextKey.Unknown                        );
            }
        }

        #endregion
    }
}
