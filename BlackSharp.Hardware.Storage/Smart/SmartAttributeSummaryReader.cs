// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Reads SMART attribute summary data from the underlying device or platform.
    /// </summary>
    internal static class SmartAttributeSummaryReader
    {
        #region Fields

        /// <summary>
        /// Defines the default NVMe warning composite temperature kelvin used when no explicit value is supplied.
        /// </summary>
        private const ushort NvmeDefaultWarningCompositeTemperatureKelvin = 0x0157;

        /// <summary>
        /// Defines the default NVMe critical composite temperature kelvin used when no explicit value is supplied.
        /// </summary>
        private const ushort NvmeDefaultCriticalCompositeTemperatureKelvin = 0x015C;

        /// <summary>
        /// Defines the fixed power on count attribute ID value used by this component.
        /// </summary>
        private const byte PowerOnCountAttributeID = 0x0C;

        /// <summary>
        /// Defines the fixed power on hours attribute ID value used by this component.
        /// </summary>
        private const byte PowerOnHoursAttributeID = 0x09;

        /// <summary>
        /// Defines the fixed temperature attribute ID value used by this component.
        /// </summary>
        private const byte TemperatureAttributeID = 0xC2;

        /// <summary>
        /// Defines the fixed airflow temperature attribute ID value used by this component.
        /// </summary>
        private const byte AirflowTemperatureAttributeID = 0xBE;

        /// <summary>
        /// Defines the fixed ymtc temperature attribute ID value used by this component.
        /// </summary>
        private const byte YmtcTemperatureAttributeID = 0xF3;

        /// <summary>
        /// Defines the fixed generic temperature attribute ID value used by this component.
        /// </summary>
        private const byte GenericTemperatureAttributeID = 0xE7;

        private const ulong BytesPerGigabyte = 1000UL * 1000UL * 1000UL;
        private const ulong BytesPerMiB      = 1024UL * 1024UL;

        #endregion

        #region Public

        /// <summary>
        /// Retrieves temperature.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested temperature.</returns>
        public static int? GetTemperature(StorageDevice device)
        {
            if (device == null)
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            // NVMe reports temperature in its health log; ATA profiles require vendor-aware attribute selection and byte decoding.
            if (IsNvme(device, profile))
            {
                var nvmeTemperature = FindAttribute(device, Constants.NvmeSmartAttributeIDs.CompositeTemperature);

                if (nvmeTemperature == null)
                {
                    return null;
                }

                return KelvinToCelsius((ushort)nvmeTemperature.RawValue);
            }

            var value = ExtractAtaTemperatureFromC2(device, FindAttribute(device, TemperatureAttributeID));

            if (value.HasValue)
            {
                return value;
            }

            value = ExtractAtaTemperatureFromByte0(FindAttribute(device, AirflowTemperatureAttributeID));

            if (value.HasValue)
            {
                return value;
            }

            if (profile == SmartAttributeProfile.Ymtc)
            {
                value = ExtractAtaTemperatureFromByte0(FindAttribute(device, YmtcTemperatureAttributeID));

                if (value.HasValue)
                {
                    return value;
                }
            }

            if (profile == SmartAttributeProfile.Smart || profile == SmartAttributeProfile.Unknown)
            {
                value = ExtractAtaTemperatureFromByte0(FindAttribute(device, GenericTemperatureAttributeID));

                if (value.HasValue)
                {
                    return value;
                }
            }

            return null;
        }

        /// <summary>
        /// Retrieves health.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested health.</returns>
        public static int? GetHealth(StorageDevice device)
        {
            // Combine device status with profile-specific critical attributes so a missing SMART flag does not conceal a known failure signal.
            if (device == null)
            {
                return null;
            }

            var profile  = SmartAttributeProfileResolver.Resolve(device);
            var settings = SmartAttributeSummarySettingsResolver.Resolve(device);

            if (IsNvme(device, profile))
            {
                var percentageUsed = FindAttribute(device, Constants.NvmeSmartAttributeIDs.PercentageUsed);

                if (percentageUsed == null)
                {
                    return null;
                }

                var used = (int)percentageUsed.RawValue;

                if (used < 0)
                {
                    return null;
                }

                return ClampPercentage(100 - used);
            }

            var value = GetLifeFromSpecialAttribute(device, profile, settings);

            if (value.HasValue)
            {
                return value;
            }

            return null;
        }

        /// <summary>
        /// Retrieves host reads.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested host reads.</returns>
        public static ulong? GetHostReads(StorageDevice device)
        {
            // Prefer the normalized NVMe counter, then fall back to profiled ATA host-read attributes.
            if (device == null)
            {
                return null;
            }

            var profile  = SmartAttributeProfileResolver.Resolve(device);
            var settings = SmartAttributeSummarySettingsResolver.Resolve(device);

            if (IsNvme(device, profile))
            {
                var entry = FindAttribute(device, Constants.NvmeSmartAttributeIDs.DataUnitsRead);

                return entry == null ? null : ConvertNvmeDataUnitsToBytes(entry.RawValue);
            }

            var attribute = FindAttribute(device, 0xF2);

            if (attribute == null)
            {
                return null;
            }

            if (profile == SmartAttributeProfile.Toshiba && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes)
            {
                return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(attribute), BytesPerGigabyte);
            }

            if (profile == SmartAttributeProfile.SiliconMotionCVC && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes)
            {
                return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(attribute), BytesPerGigabyte);
            }

            if (profile == SmartAttributeProfile.Intel
             || profile == SmartAttributeProfile.Toshiba
             || profile == SmartAttributeProfile.SiliconMotion)
            {
                return Convert32MiBUnitsToBytes(attribute.RawValue);
            }

            if (profile == SmartAttributeProfile.Samsung)
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, true, SmartHostReadWriteUnit.Unit512Bytes);
            }

            if (profile == SmartAttributeProfile.JMicron60x
             || profile == SmartAttributeProfile.JMicron61x
             || profile == SmartAttributeProfile.JMicron66x)
            {
                return ConvertHostUnitsToBytes(attribute, SmartHostReadWriteUnit.Unit512Bytes, false, SmartHostReadWriteUnit.Unit512Bytes);
            }

            if (profile == SmartAttributeProfile.Plextor)
            {
                return Convert32MiBUnitsToBytes(attribute.RawValue);
            }

            if (IsSanDiskGbStyleProfile(profile) && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes)
            {
                return ConvertUnitsToBytes(attribute.RawValue, BytesPerGigabyte);
            }

            if (IsSanDiskBaseProfile(profile))
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, false, SmartHostReadWriteUnit.Unit512Bytes);
            }

            if (profile == SmartAttributeProfile.SSD)
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, false, SmartHostReadWriteUnit.Unknown);
            }

            if (UsesConfiguredHostUnits(profile))
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, false, SmartHostReadWriteUnit.UnitGigabytes);
            }

            return null;
        }

        /// <summary>
        /// Retrieves host writes.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested host writes.</returns>
        public static ulong? GetHostWrites(StorageDevice device)
        {
            if (device == null)
            {
                return null;
            }

            var profile  = SmartAttributeProfileResolver.Resolve(device);
            var settings = SmartAttributeSummarySettingsResolver.Resolve(device);

            // Prefer vendor-specific counters before falling back to the commonly used F1 attribute.
            if (IsNvme(device, profile))
            {
                var entry = FindAttribute(device, Constants.NvmeSmartAttributeIDs.DataUnitsWritten);

                return entry == null ? null : ConvertNvmeDataUnitsToBytes(entry.RawValue);
            }

            if (profile == SmartAttributeProfile.Ocz)
            {
                var ocz = FindAttribute(device, 0xE8);

                if (ocz != null)
                {
                    return Convert512ByteUnitsToBytes(ocz.RawValue);
                }
            }

            if (profile == SmartAttributeProfile.Intel)
            {
                var intel = FindAttribute(device, 0xE1);

                if (intel != null)
                {
                    return Convert32MiBUnitsToBytes(intel.RawValue);
                }
            }

            if (profile == SmartAttributeProfile.IntelDc)
            {
                var intelDc = FindAttribute(device, 0xEB);

                if (intelDc != null)
                {
                    return Convert32MiBUnitsToBytes(intelDc.RawValue);
                }
            }

            if (profile == SmartAttributeProfile.Micron || profile == SmartAttributeProfile.MicronMU03)
            {
                var micron = FindAttribute(device, 0xF6);

                if (micron != null)
                {
                    return Convert512ByteUnitsToBytes(micron.RawValue);
                }
            }

            var attribute = FindAttribute(device, 0xF1);

            if (attribute == null)
            {
                return null;
            }

            if (profile == SmartAttributeProfile.IntelDc)
            {
                return null;
            }

            if (profile == SmartAttributeProfile.Toshiba && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes)
            {
                return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(attribute), BytesPerGigabyte);
            }

            if (profile == SmartAttributeProfile.SiliconMotionCVC && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes)
            {
                return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(attribute), BytesPerGigabyte);
            }

            if (profile == SmartAttributeProfile.Intel
             || profile == SmartAttributeProfile.Toshiba
             || profile == SmartAttributeProfile.Kioxia
             || profile == SmartAttributeProfile.SiliconMotion)
            {
                return Convert32MiBUnitsToBytes(attribute.RawValue);
            }

            if (profile == SmartAttributeProfile.Samsung)
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, true, SmartHostReadWriteUnit.Unit512Bytes);
            }

            if (profile == SmartAttributeProfile.Apacer)
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, false, SmartHostReadWriteUnit.Unit512Bytes);
            }

            if (profile == SmartAttributeProfile.JMicron60x
             || profile == SmartAttributeProfile.JMicron61x
             || profile == SmartAttributeProfile.JMicron66x)
            {
                return ConvertHostUnitsToBytes(attribute, SmartHostReadWriteUnit.Unit512Bytes, false, SmartHostReadWriteUnit.Unit512Bytes);
            }

            if (profile == SmartAttributeProfile.Plextor)
            {
                return Convert32MiBUnitsToBytes(attribute.RawValue);
            }

            if (IsSanDiskGbStyleProfile(profile) && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes)
            {
                return ConvertUnitsToBytes(attribute.RawValue, BytesPerGigabyte);
            }

            if (IsSanDiskBaseProfile(profile))
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, false, SmartHostReadWriteUnit.Unit512Bytes);
            }

            if (profile == SmartAttributeProfile.SSD)
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, false, SmartHostReadWriteUnit.Unknown);
            }

            if (UsesConfiguredHostUnits(profile))
            {
                return ConvertHostUnitsToBytes(attribute, settings.HostReadWriteUnit, false, SmartHostReadWriteUnit.UnitGigabytes);
            }

            return null;
        }

        /// <summary>
        /// Retrieves nand writes.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested nand writes.</returns>
        public static ulong? GetNandWrites(StorageDevice device)
        {
            if (device == null)
            {
                return null;
            }

            var profile  = SmartAttributeProfileResolver.Resolve(device);
            var settings = SmartAttributeSummarySettingsResolver.Resolve(device);

            // NAND-write counters move between E9, F9, and other vendor slots, and their raw units vary by profile.
            if (IsNvme(device, profile))
            {
                return null;
            }

            if (profile == SmartAttributeProfile.IntelDc)
            {
                var f1 = FindAttribute(device, 0xF1);

                if (f1 != null)
                {
                    return Convert32MiBUnitsToBytes(f1.RawValue);
                }
            }

            var f9 = FindAttribute(device, 0xF9);

            if (f9 != null)
            {
                if (profile == SmartAttributeProfile.Intel
                 || profile == SmartAttributeProfile.Realtek
                 || profile == SmartAttributeProfile.WDC
                 || profile == SmartAttributeProfile.SanDiskHP
                 || profile == SmartAttributeProfile.SanDiskHPVenus
                 || profile == SmartAttributeProfile.SanDiskLenovoHelenVenus
                 || (IsSanDiskGbStyleProfile(profile) && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes))
                {
                    return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(f9), BytesPerGigabyte);
                }

                if (profile == SmartAttributeProfile.OczVector)
                {
                    // This profile counts 16-KiB units. Keep that byte scale when converting
                    // the lifetime counter; treating each unit as 16 MiB overstates it.
                    return ConvertUnitsToBytes(f9.RawValue, 16UL * 1024UL);
                }
            }

            var e9 = FindAttribute(device, 0xE9);

            if (e9 != null)
            {
                if ((profile == SmartAttributeProfile.SanDisk
                  || profile == SmartAttributeProfile.SanDiskGb
                  || profile == SmartAttributeProfile.SanDiskLenovo
                  || profile == SmartAttributeProfile.SanDiskCloud)
                 && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes)
                {
                    var raw = StorageHealthUtilities.GetRawUInt32(e9);

                    if (settings.NandWriteUnit == SmartNandWriteUnit.Unit1MiB)
                    {
                        return ConvertUnitsToBytes(raw, BytesPerMiB);
                    }

                    return ConvertUnitsToBytes(raw, BytesPerGigabyte);
                }

                if (profile == SmartAttributeProfile.Plextor
                 || profile == SmartAttributeProfile.Kingston
                 || profile == SmartAttributeProfile.KingstonSuv
                 || profile == SmartAttributeProfile.KingstonKC600
                 || profile == SmartAttributeProfile.KingstonDC500
                 || profile == SmartAttributeProfile.WDC
                 || profile == SmartAttributeProfile.Ssstc
                 || profile == SmartAttributeProfile.Seagate
                 || profile == SmartAttributeProfile.SeagateIronWolf
                 || profile == SmartAttributeProfile.SeagateBarraCuda
                 || profile == SmartAttributeProfile.Ymtc
                 || profile == SmartAttributeProfile.SiliconMotionCVC)
                {
                    return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(e9), BytesPerGigabyte);
                }

                if (profile == SmartAttributeProfile.JMicron60x
                 || profile == SmartAttributeProfile.JMicron61x
                 || profile == SmartAttributeProfile.JMicron66x
                 || profile == SmartAttributeProfile.AdataIndustrial)
                {
                    return Convert512ByteUnitsToBytes(e9.RawValue);
                }

                if (profile == SmartAttributeProfile.Maxiotek)
                {
                    return settings.HostReadWriteUnit == SmartHostReadWriteUnit.Unit512Bytes
                         ? Convert512ByteUnitsToBytes(e9.RawValue)
                         : ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(e9), BytesPerGigabyte);
                }
            }

            var ea = FindAttribute(device, 0xEA);

            if (ea != null)
            {
                if (profile == SmartAttributeProfile.Kingston
                 || profile == SmartAttributeProfile.Seagate
                 || (profile == SmartAttributeProfile.SKhynix && settings.HostReadWriteUnit == SmartHostReadWriteUnit.UnitGigabytes))
                {
                    return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(ea), BytesPerGigabyte);
                }
            }

            var f5 = FindAttribute(device, 0xF5);

            if (f5 != null)
            {
                if (profile == SmartAttributeProfile.Micron)
                {
                    return ConvertUnitsToBytes(f5.RawValue, 8UL * 1024UL);
                }

                if (profile == SmartAttributeProfile.MicronMU03
                 || profile == SmartAttributeProfile.KingstonKC600
                 || profile == SmartAttributeProfile.SiliconMotion
                 || profile == SmartAttributeProfile.Scy)
                {
                    return Convert32MiBUnitsToBytes(f5.RawValue);
                }

                if (profile == SmartAttributeProfile.Recadata)
                {
                    return ConvertUnitsToBytes(f5.RawValue, BytesPerGigabyte);
                }
            }

            var fa = FindAttribute(device, 0xFA);

            if (fa != null && profile == SmartAttributeProfile.Realtek)
            {
                return ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(fa), BytesPerGigabyte);
            }

            return null;
        }

        /// <summary>
        /// Retrieves total bytes erased.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>Total bytes erased, when available.</returns>
        public static ulong? GetBytesErased(StorageDevice device)
        {
            // Resolve the vendor profile before selecting and converting its lifetime erase counter.
            if (device == null)
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            if (profile != SmartAttributeProfile.SandForce)
            {
                return null;
            }

            var entry = FindAttribute(device, 0x64);

            return entry == null ? null : ConvertUnitsToBytes(StorageHealthUtilities.GetRawUInt32(entry), BytesPerGigabyte);
        }

        /// <summary>
        /// Retrieves wear leveling count.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested wear leveling count.</returns>
        public static int? GetWearLevelingCount(StorageDevice device)
        {
            if (device == null)
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            if (profile != SmartAttributeProfile.Samsung)
            {
                return null;
            }

            var entry = FindAttribute(device, 0xB1);

            if (entry == null)
            {
                return null;
            }

            return (int)StorageHealthUtilities.GetRawUInt32(entry);
        }

        /// <summary>
        /// Retrieves power on count.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested power on count.</returns>
        public static ulong? GetPowerOnCount(StorageDevice device)
        {
            if (device == null)
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            // Power-cycle counters use a standard NVMe field but several ATA vendors relocate or repurpose attribute 0x0C.
            if (IsNvme(device, profile))
            {
                var nvmePowerCycles = FindAttribute(device, Constants.NvmeSmartAttributeIDs.PowerCycles);

                return nvmePowerCycles?.RawValue;
            }

            if (profile == SmartAttributeProfile.SanDiskCloud)
            {
                ulong count = 0;
                bool  found = false;

                var cleanShutdowns = FindAttribute(device, 0xBF);

                if (cleanShutdowns != null)
                {
                    count += StorageHealthUtilities.GetRawUInt32(cleanShutdowns) + 1UL;
                    found = true;
                }

                var uncleanShutdowns = FindAttribute(device, 0xC0);

                if (uncleanShutdowns != null)
                {
                    count += StorageHealthUtilities.GetRawUInt32(uncleanShutdowns);
                    found = true;
                }

                if (found)
                {
                    return count;
                }
            }

            var entry = FindAttribute(device, PowerOnCountAttributeID, 0xC0);

            if (entry == null)
            {
                return null;
            }

            if (profile == SmartAttributeProfile.Indilinx)
            {
                return (ulong)((entry.WorstValue << 8) + entry.CurrentValue);
            }

            return StorageHealthUtilities.GetRawUInt32(entry);
        }

        /// <summary>
        /// Retrieves power on hours.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested power on hours.</returns>
        public static ulong? GetPowerOnHours(StorageDevice device)
        {
            // Select the profile before interpreting attribute IDs: NVMe has a dedicated counter,
            // while ATA vendors may store hours or minutes under different IDs.
            if (device == null)
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            if (IsNvme(device, profile))
            {
                var nvmePowerOnHours = FindAttribute(device, Constants.NvmeSmartAttributeIDs.PowerOnHours);

                return nvmePowerOnHours?.RawValue;
            }

            var entry = FindAttribute(device, PowerOnHoursAttributeID);

            if (entry == null)
            {
                return null;
            }

            if (profile == SmartAttributeProfile.Indilinx)
            {
                return (ulong)((entry.WorstValue << 8) + entry.CurrentValue);
            }

            return StorageHealthUtilities.GetRawUInt32(entry);
        }

        /// <summary>
        /// Retrieves temperature warning.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested temperature warning.</returns>
        public static int? GetTemperatureWarning(StorageDevice device)
        {
            return GetNvmeTemperatureThreshold(device, 266, NvmeDefaultWarningCompositeTemperatureKelvin);
        }

        /// <summary>
        /// Retrieves temperature critical.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested temperature critical.</returns>
        public static int? GetTemperatureCritical(StorageDevice device)
        {
            return GetNvmeTemperatureThreshold(device, 268, NvmeDefaultCriticalCompositeTemperatureKelvin);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves NVMe temperature threshold.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="defaultKelvin">The default kelvin used by the operation.</param>
        /// <returns>The requested NVMe temperature threshold.</returns>
        internal static int? GetNvmeTemperatureThreshold(StorageDevice device, int offset, ushort defaultKelvin)
        {
            if (device == null)
            {
                return null;
            }

            var profile = SmartAttributeProfileResolver.Resolve(device);

            if (!IsNvme(device, profile))
            {
                return null;
            }

            var kelvin = GetNvmeIdentifyTemperatureThresholdKelvin(device, offset, defaultKelvin);

            return KelvinToCelsius(kelvin);
        }

        /// <summary>
        /// Determines whether NVMe.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsNvme(StorageDevice device, SmartAttributeProfile profile)
        {
            return profile == SmartAttributeProfile.NVMe
                || (device != null && device.Nvme.SmartLogData != null && device.Nvme.SmartLogData.Length > 0);
        }

        /// <summary>
        /// Retrieves life from special attribute.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="settings">The settings used by the operation.</param>
        /// <returns>The requested life from special attribute.</returns>
        internal static int? GetLifeFromSpecialAttribute(StorageDevice device, SmartAttributeProfile profile, SmartAttributeSummarySettings settings)
        {
            SmartAttributeEntry entry;

            // Check model-specific wear indicators in priority order because some drives expose more than one candidate.
            if (profile == SmartAttributeProfile.Samsung)
            {
                entry = FindAttribute(device, 0xB1);

                if (entry != null)
                {
                    return ClampPercentage(entry.CurrentValue);
                }

                entry = FindAttribute(device, 0xE9);

                if (entry != null)
                {
                    return ClampPercentage(entry.CurrentValue);
                }
            }

            if (profile == SmartAttributeProfile.Toshiba || profile == SmartAttributeProfile.Kioxia)
            {
                entry = FindAttribute(device, 0xAD);

                if (entry != null)
                {
                    var current = entry.CurrentValue;

                    if (current >= 100 && current <= 200)
                    {
                        return ClampPercentage(current - 100);
                    }

                    return ClampPercentage(current);
                }
            }

            if (profile == SmartAttributeProfile.Micron
             || profile == SmartAttributeProfile.MicronMU02
             || profile == SmartAttributeProfile.MicronMU03
             || profile == SmartAttributeProfile.IntelDc
             || profile == SmartAttributeProfile.SiliconMotionCVC)
            {
                entry = FindAttribute(device, 0xCA);

                if (entry != null)
                {
                    return ClampPercentage(entry.CurrentValue);
                }
            }

            if (profile == SmartAttributeProfile.Plextor)
            {
                entry = FindAttribute(device, 0xE8);

                if (entry != null)
                {
                    return ClampPercentage(entry.CurrentValue);
                }
            }

            if (profile == SmartAttributeProfile.Indilinx)
            {
                entry = FindAttribute(device, 0xD1);

                if (entry != null)
                {
                    return ClampPercentage(entry.CurrentValue);
                }
            }

            if (profile == SmartAttributeProfile.SanDiskHP
             || profile == SmartAttributeProfile.SanDiskHPVenus)
            {
                entry = FindAttribute(device, 0xC9);

                if (entry != null)
                {
                    return ClampPercentage(entry.CurrentValue);
                }
            }

            if (profile == SmartAttributeProfile.Realtek
             || profile == SmartAttributeProfile.SiliconMotion
             || ((profile == SmartAttributeProfile.Kingston
               || profile == SmartAttributeProfile.KingstonKC600)
              && settings.HostReadWriteUnit == SmartHostReadWriteUnit.Unit32MiB))
            {
                entry = FindAttribute(device, 0xA9);

                if (entry != null)
                {
                    return EvaluateLifeWithFlags(entry, settings.LifeFlags);
                }
            }

            if (profile == SmartAttributeProfile.WDC
             || IsSanDiskBaseProfile(profile))
            {
                var sandiskLife = EvaluateSanDiskAndWdcLife(device, profile, settings);

                if (sandiskLife.HasValue)
                {
                    return sandiskLife;
                }
            }

            if (profile == SmartAttributeProfile.Intel
             || profile == SmartAttributeProfile.Ocz
             || profile == SmartAttributeProfile.OczVector
             || profile == SmartAttributeProfile.SKhynix)
            {
                entry = FindAttribute(device, 0xE9);

                if (entry != null)
                {
                    return EvaluateLifeWithFlags(entry, settings.LifeFlags);
                }
            }

            if (profile == SmartAttributeProfile.JMicron60x
             || profile == SmartAttributeProfile.JMicron61x
             || profile == SmartAttributeProfile.JMicron66x
             || profile == SmartAttributeProfile.MicronMU03)
            {
                entry = FindAttribute(device, 0xF2);

                if (entry != null)
                {
                    return ClampPercentage(entry.CurrentValue);
                }
            }

            entry = FindAttribute(device, 0xE7);

            if (entry != null)
            {
                return EvaluateLifeWithFlags(entry, settings.LifeFlags);
            }

            return null;
        }

        /// <summary>
        /// Processes evaluate SanDisk and wdc life for the SMART attribute summary component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="settings">The settings used by the operation.</param>
        /// <returns>The value produced by evaluate SanDisk and wdc life.</returns>
        internal static int? EvaluateSanDiskAndWdcLife(StorageDevice device, SmartAttributeProfile profile, SmartAttributeSummarySettings settings)
        {
            // SanDisk and WDC firmware families encode remaining life in different attributes and sometimes invert the raw value.
            if (profile == SmartAttributeProfile.SanDiskCloud)
            {
                var f5 = FindAttribute(device, 0xF5);

                if (f5 != null)
                {
                    return ClampPercentage(f5.CurrentValue);
                }

                return null;
            }

            if (profile == SmartAttributeProfile.SanDiskLenovoHelenVenus)
            {
                var e9 = FindAttribute(device, 0xE9);

                if (e9 != null)
                {
                    return ClampPercentage(e9.CurrentValue);
                }
            }

            var e6 = FindAttribute(device, 0xE6);

            if (e6 == null)
            {
                return null;
            }

            if (profile == SmartAttributeProfile.SanDiskDell)
            {
                return ClampPercentage(e6.CurrentValue);
            }

            if (settings.LifeFlags.HasFlag(SmartLifeInterpretationFlags.SanDiskUsbMemory))
            {
                return null;
            }

            if (settings.LifeFlags.HasFlag(SmartLifeInterpretationFlags.SanDiskHundredthsInTwoBytes))
            {
                int value = 100 - (ushort)e6.RawValue / 100;

                return ClampPercentage(value);
            }

            if (settings.LifeFlags.HasFlag(SmartLifeInterpretationFlags.SanDiskCurrentValue))
            {
                return ClampPercentage(e6.CurrentValue);
            }

            int defaultValue = 100 - StorageHealthUtilities.GetRawByte(e6.RawValue, 1);

            return ClampPercentage(defaultValue);
        }

        /// <summary>
        /// Processes evaluate life with flags for the SMART attribute summary component.
        /// </summary>
        /// <param name="entry">The entry used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <returns>The value produced by evaluate life with flags.</returns>
        internal static int? EvaluateLifeWithFlags(SmartAttributeEntry entry, SmartLifeInterpretationFlags flags)
        {
            if (entry == null)
            {
                return null;
            }

            if (flags.HasFlag(SmartLifeInterpretationFlags.RawValueIncrement))
            {
                return ClampPercentage(100 - StorageHealthUtilities.GetRawByte(entry.RawValue, 0));
            }

            if (flags.HasFlag(SmartLifeInterpretationFlags.RawValue))
            {
                return ClampPercentage(StorageHealthUtilities.GetRawByte(entry.RawValue, 0));
            }

            return ClampPercentage(entry.CurrentValue);
        }

        /// <summary>
        /// Retrieves NVMe identify temperature threshold kelvin.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="defaultValue">The default value used by the operation.</param>
        /// <returns>The requested NVMe identify temperature threshold kelvin.</returns>
        internal static ushort GetNvmeIdentifyTemperatureThresholdKelvin(StorageDevice device, int offset, ushort defaultValue)
        {
            var value = TryReadNvmeIdentifyThresholdKelvin(device?.Nvme.IdentifyControllerData, offset);

            if (!value.HasValue)
            {
                value = TryReadNvmeIdentifyThresholdKelvin(device?.Nvme.IntelIdentifyControllerData, offset);
            }

            var threshold = value.GetValueOrDefault();

            return threshold == 0 ? defaultValue : threshold;
        }

        /// <summary>
        /// Attempts to read NVMe identify threshold kelvin.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The value produced by try read NVMe identify threshold kelvin.</returns>
        internal static ushort? TryReadNvmeIdentifyThresholdKelvin(byte[] data, int offset)
        {
            return data.TryToUInt16LittleEndian(offset, out var value)
                 ? value
                 : (ushort?)null;
        }

        /// <summary>
        /// Processes find attribute for the SMART attribute summary component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ids">The IDs used by the operation.</param>
        /// <returns>The value produced by find attribute.</returns>
        internal static SmartAttributeEntry FindAttribute(StorageDevice device, params byte[] ids)
        {
            if (device == null || device.SmartAttributes == null || ids == null || ids.Length == 0)
            {
                return null;
            }

            // IDs are supplied in interpretation priority order because vendors often expose overlapping aliases.
            for (int idIndex = 0; idIndex < ids.Length; ++idIndex)
            {
                byte id = ids[idIndex];

                foreach (var entry in device.SmartAttributes)
                {
                    if (entry != null && entry.ID == id)
                    {
                        return entry;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Processes extract ATA temperature from C 2 for the SMART attribute summary component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="entry">The entry used by the operation.</param>
        /// <returns>The value produced by extract ATA temperature from C 2.</returns>
        internal static int? ExtractAtaTemperatureFromC2(StorageDevice device, SmartAttributeEntry entry)
        {
            if (entry == null)
            {
                return null;
            }

            var raw0 = StorageHealthUtilities.GetRawByte(entry.RawValue, 0);
            var raw1 = StorageHealthUtilities.GetRawByte(entry.RawValue, 1);

            var rawUInt = (uint)(entry.RawValue & 0xFFFFFFFFUL);

            // Attribute C2 is vendor-defined in practice. Model-specific encodings take precedence
            // over the conventional first-byte Celsius value.
            var text = (device?.ProductName ?? string.Empty) + " " + (device?.DisplayName ?? string.Empty);

            int? value = null;

            if (text.IndexOf("SAMSUNG SV", StringComparison.OrdinalIgnoreCase) >= 0 && (raw1 != 0 || raw0 > 70))
            {
                value = (int)(rawUInt / 10U);
            }
            else if (raw0 > 0)
            {
                value = raw0;
            }
            else if (rawUInt > 0 && rawUInt < 1000)
            {
                value = (int)(rawUInt / 10U);
            }

            if (!value.HasValue || value.Value >= 100)
            {
                return null;
            }

            return value;
        }

        /// <summary>
        /// Processes extract ATA temperature from byte 0 for the SMART attribute summary component.
        /// </summary>
        /// <param name="entry">The entry used by the operation.</param>
        /// <returns>The value produced by extract ATA temperature from byte 0.</returns>
        internal static int? ExtractAtaTemperatureFromByte0(SmartAttributeEntry entry)
        {
            if (entry == null)
            {
                return null;
            }

            var value = StorageHealthUtilities.GetRawByte(entry.RawValue, 0);

            if (value <= 0 || value >= 100)
            {
                return null;
            }

            return value;
        }

        /// <summary>
        /// Converts a profiled host counter to an exact byte count.
        /// </summary>
        /// <param name="entry">The entry used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="preferUInt32ForGigabytes">The prefer UInt32 for gigabytes used by the operation.</param>
        /// <param name="defaultUnit">The default unit used by the operation.</param>
        /// <returns>Bytes, or null when the conversion overflows.</returns>
        internal static ulong? ConvertHostUnitsToBytes(
            SmartAttributeEntry entry,
            SmartHostReadWriteUnit unit,
            bool preferUInt32ForGigabytes,
            SmartHostReadWriteUnit defaultUnit)
        {
            // The selected unit belongs to the vendor profile. Overflow must stay unknown
            // rather than wrap or saturate to an unrelated lifetime value.
            if (entry == null)
            {
                return null;
            }

            var effectiveUnit = unit == SmartHostReadWriteUnit.Unknown ? defaultUnit : unit;

            switch (effectiveUnit)
            {
                case SmartHostReadWriteUnit.Unit512Bytes:
                    return Convert512ByteUnitsToBytes(entry.RawValue);
                case SmartHostReadWriteUnit.Unit1MiB:
                    return ConvertUnitsToBytes(entry.RawValue, BytesPerMiB);
                case SmartHostReadWriteUnit.Unit16MiB:
                    return ConvertUnitsToBytes(entry.RawValue, 16UL * BytesPerMiB);
                case SmartHostReadWriteUnit.Unit32MiB:
                    return Convert32MiBUnitsToBytes(entry.RawValue);
                case SmartHostReadWriteUnit.UnitGigabytes:
                    return ConvertUnitsToBytes(preferUInt32ForGigabytes
                        ? StorageHealthUtilities.GetRawUInt32(entry) : entry.RawValue, BytesPerGigabyte);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Processes uses configured host units for the SMART attribute summary component.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool UsesConfiguredHostUnits(SmartAttributeProfile profile)
        {
            switch (profile)
            {
                case SmartAttributeProfile.SandForce:
                case SmartAttributeProfile.OczVector:
                case SmartAttributeProfile.Corsair:
                case SmartAttributeProfile.Kingston:
                case SmartAttributeProfile.KingstonSuv:
                case SmartAttributeProfile.KingstonKC600:
                case SmartAttributeProfile.KingstonDC500:
                case SmartAttributeProfile.KingstonSA400:
                case SmartAttributeProfile.Realtek:
                case SmartAttributeProfile.WDC:
                case SmartAttributeProfile.Ssstc:
                case SmartAttributeProfile.SKhynix:
                case SmartAttributeProfile.Phison:
                case SmartAttributeProfile.Seagate:
                case SmartAttributeProfile.SeagateIronWolf:
                case SmartAttributeProfile.SeagateBarraCuda:
                case SmartAttributeProfile.Marvell:
                case SmartAttributeProfile.Maxiotek:
                case SmartAttributeProfile.Ymtc:
                case SmartAttributeProfile.Scy:
                case SmartAttributeProfile.Recadata:
                case SmartAttributeProfile.MicronMU03:
                case SmartAttributeProfile.AdataIndustrial:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Determines whether SanDisk base profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsSanDiskBaseProfile(SmartAttributeProfile profile)
        {
            return profile == SmartAttributeProfile.SanDisk
                || profile == SmartAttributeProfile.SanDiskGb
                || profile == SmartAttributeProfile.SanDiskHP
                || profile == SmartAttributeProfile.SanDiskHPVenus
                || profile == SmartAttributeProfile.SanDiskDell
                || profile == SmartAttributeProfile.SanDiskLenovo
                || profile == SmartAttributeProfile.SanDiskLenovoHelenVenus
                || profile == SmartAttributeProfile.SanDiskCloud;
        }

        /// <summary>
        /// Determines whether SanDisk gb style profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsSanDiskGbStyleProfile(SmartAttributeProfile profile)
        {
            return profile == SmartAttributeProfile.SanDiskGb
                || profile == SmartAttributeProfile.SanDiskHP
                || profile == SmartAttributeProfile.SanDiskHPVenus
                || profile == SmartAttributeProfile.SanDiskDell
                || profile == SmartAttributeProfile.SanDiskLenovo
                || profile == SmartAttributeProfile.SanDiskLenovoHelenVenus
                || profile == SmartAttributeProfile.SanDiskCloud;
        }

        /// <summary>
        /// Converts NVMe data units to bytes.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>Bytes, or null when the conversion overflows.</returns>
        internal static ulong? ConvertNvmeDataUnitsToBytes(ulong rawValue)
        {
            return ConvertUnitsToBytes(rawValue, 1000UL * 512UL);
        }

        /// <summary>
        /// Converts 512-byte units to bytes.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>Bytes, or null when the conversion overflows.</returns>
        internal static ulong? Convert512ByteUnitsToBytes(ulong rawValue)
        {
            return ConvertUnitsToBytes(rawValue, 512UL);
        }

        /// <summary>
        /// Converts 32-MiB units to bytes.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>Bytes, or null when the conversion overflows.</returns>
        internal static ulong? Convert32MiBUnitsToBytes(ulong rawValue)
        {
            return ConvertUnitsToBytes(rawValue, 32UL * BytesPerMiB);
        }

        /// <summary>
        /// Multiplies a raw counter by its exact byte unit with an overflow check.
        /// </summary>
        /// <param name="rawValue">Counter value.</param>
        /// <param name="bytesPerUnit">Bytes represented by one counter unit.</param>
        /// <returns>Exact byte count, or null when it cannot fit in UInt64.</returns>
        internal static ulong? ConvertUnitsToBytes(ulong rawValue, ulong bytesPerUnit)
        {
            if (rawValue > ulong.MaxValue / bytesPerUnit)
            {
                return null;
            }

            return rawValue * bytesPerUnit;
        }

        /// <summary>
        /// Converts a validated NVMe temperature from kelvin to degrees Celsius.
        /// </summary>
        /// <param name="kelvin">The reported temperature in kelvin.</param>
        /// <returns>Degrees Celsius, or null for an invalid reading.</returns>
        private static int? KelvinToCelsius(ushort kelvin)
        {
            if (kelvin == 0)
            {
                return null;
            }

            int celsius = kelvin - 273;

            if (celsius <= -273 || celsius > 200)
            {
                return null;
            }

            return celsius;
        }

        /// <summary>
        /// Processes clamp percentage for the SMART attribute summary component.
        /// </summary>
        /// <param name="value">The value to use for clamp percentage.</param>
        /// <returns>The value produced by clamp percentage.</returns>
        internal static int? ClampPercentage(int value)
        {
            if (value < 0 || value > 100)
            {
                return null;
            }

            return value;
        }

        #endregion
    }
}
