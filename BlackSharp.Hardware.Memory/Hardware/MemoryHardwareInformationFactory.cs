// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Models;
using System.Globalization;

namespace BlackSharp.Hardware.Memory.Hardware
{
    /// <summary>
    /// Creates memory hardware information instances from the available platform data.
    /// </summary>
    internal static class MemoryHardwareInformationFactory
    {
        #region Public

        /// <summary>
        /// Processes create for the memory hardware information component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>The create entries.</returns>
        public static IReadOnlyList<IHardwareInformation> Create(MemoryModuleSnapshot snapshot)
        {
            var result = new List<IHardwareInformation>();
            var data   = snapshot.StaticData;
            var prefix = snapshot.IDPrefix();

            // Keep immutable module/SPD identity, voltage, timing, capacity and profile data in the information list.
            // Live temperature and PMIC measurements are exposed as sensors and remain outside this static metadata.
            Add(result, prefix, HardwareTextKey.MemoryType                 , HardwareTextKey.General      , HardwareInformationKind.Enumeration, data.MemoryType.ToString()         );
            Add(result, prefix, HardwareTextKey.SPDMemoryType              , HardwareTextKey.General      , HardwareInformationKind.Enumeration, SPDDecoderUtilities.DecodeSPDMemoryType(data.SPDMemoryTypeCode), StringUtilities.FormatHex(data.SPDMemoryTypeCode));
            Add(result, prefix, HardwareTextKey.SPDRevision                , HardwareTextKey.General      , HardwareInformationKind.Version    , data.SPDRevision                   );
            Add(result, prefix, HardwareTextKey.ModuleType                 , HardwareTextKey.General      , HardwareInformationKind.Enumeration, data.ModuleType                    );
            Add(result, prefix, HardwareTextKey.ModuleManufacturer         , HardwareTextKey.Manufacturing, HardwareInformationKind.Identifier , data.ModuleManufacturer            );
            Add(result, prefix, HardwareTextKey.ModuleManufacturingLocation, HardwareTextKey.Manufacturing, HardwareInformationKind.Identifier , data.ModuleManufacturingLocation   );
            Add(result, prefix, HardwareTextKey.ModuleManufacturingDate    , HardwareTextKey.Manufacturing, HardwareInformationKind.Text       , data.ModuleManufacturingDate       );
            Add(result, prefix, HardwareTextKey.ModuleSerialNumber         , HardwareTextKey.Manufacturing, HardwareInformationKind.Identifier , data.ModuleSerialNumber            );
            Add(result, prefix, HardwareTextKey.ModulePartNumber           , HardwareTextKey.Manufacturing, HardwareInformationKind.Text       , data.ModulePartNumber              );
            Add(result, prefix, HardwareTextKey.ModuleRevisionCode         , HardwareTextKey.Manufacturing, HardwareInformationKind.Identifier , data.ModuleRevisionCode            );
            Add(result, prefix, HardwareTextKey.DRAMManufacturer           , HardwareTextKey.Manufacturing, HardwareInformationKind.Identifier , data.DRAMManufacturer              );
            Add(result, prefix, HardwareTextKey.DRAMStepping               , HardwareTextKey.Manufacturing, HardwareInformationKind.Identifier , data.DRAMStepping                  );
            Add(result, prefix, HardwareTextKey.ModuleOrganization         , HardwareTextKey.Module       , HardwareInformationKind.Bytes      , data.ModuleOrganization            );
            Add(result, prefix, HardwareTextKey.ModuleMemoryBusWidth       , HardwareTextKey.Module       , HardwareInformationKind.Bytes      , data.ModuleMemoryBusWidth          );
            Add(result, prefix, HardwareTextKey.NominalVoltage             , HardwareTextKey.Module       , HardwareInformationKind.Text       , FormatVoltageSummary(data.Voltages));

            AddVoltages(result, prefix, data.Voltages, HardwareTextKey.Voltages, HardwareTextKey.Voltage.ToString());

            AddTimings(result, prefix, data.SDRAMTimings);

            if (data.CapacityGB.HasValue)
            {
                Add(
                    result,
                    prefix,
                    nameof(MemoryStaticData.CapacityGB),
                    HardwareTextTranslation.GetText(HardwareTextKey.Capacity),
                    HardwareTextKey.Module,
                    HardwareInformationKind.Number,
                    data.CapacityGB.Value.ToString("0.###", CultureInfo.InvariantCulture),
                    data.CapacityGB.Value.ToString(CultureInfo.InvariantCulture));
            }

            if (snapshot.Location.SlotName != null)
            {
                Add(result, prefix, nameof(MemoryModuleLocation.SlotName), SensorNameTranslation.GetText(SensorNameKey.Dimm),
                    HardwareTextKey.Module, HardwareInformationKind.Identifier, snapshot.Location.SlotName);
            }

            var hasThermalSensor = snapshot.GetThermalCapability();

            if (hasThermalSensor.HasValue)
            {
                Add(result, prefix, HardwareTextKey.HasThermalSensor, HardwareTextKey.Module,
                    HardwareInformationKind.Boolean, HardwareTextTranslation.GetBoolean(hasThermalSensor.Value));
            }

            Add(result, prefix, HardwareTextKey.SPDLength       , HardwareTextKey.SPD   , HardwareInformationKind.Integer, data.SPDLength.ToString(CultureInfo.InvariantCulture), data.SPDLength.ToString(CultureInfo.InvariantCulture));
            Add(result, prefix, HardwareTextKey.BaseCRC         , HardwareTextKey.SPD   , HardwareInformationKind.Identifier, data.BaseCRC, data.BaseCRCValid?.ToString() ?? string.Empty);

            // Publish every decoded extension profile and its detailed timing information.
            foreach (var profile in data.ExtensionProfiles)
            {
                Add(
                    result,
                    prefix,
                    HardwareIDUtilities.CombineSegments(HardwareTextKey.Profile.ToString(), profile.ProfileKind.ToString(), profile.Offset.ToString("X3", CultureInfo.InvariantCulture)),
                    HardwareTextTranslation.GetText(HardwareTextKey.Profile) + " " + profile.ProfileKind,
                    HardwareTextKey.Profiles,
                    HardwareInformationKind.Text,
                    FormatProfileName(profile),
                    FormatProfileDetails(profile));

                AddVoltages(
                    result,
                    prefix,
                    profile.Voltages,
                    HardwareTextKey.ProfileVoltages,
                    HardwareIDUtilities.CombineSegments(HardwareTextKey.ProfileVoltages.ToString(), profile.ProfileKind.ToString(), profile.Offset.ToString("X3", CultureInfo.InvariantCulture)));
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes add for the memory hardware information component.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="category">The category used by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="value">The value to use for add.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void Add(
            List<IHardwareInformation> result,
            string prefix,
            HardwareTextKey name,
            HardwareTextKey category,
            HardwareInformationKind kind,
            string value,
            string rawValue = "")
        {
            Add(result, prefix, name.ToString(), HardwareTextTranslation.GetText(name), category, kind, value, rawValue);
        }

        /// <summary>
        /// Processes add for the memory hardware information component.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="informationID">The information identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="category">The category used by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="value">The value to use for add.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void Add(
            List<IHardwareInformation> result,
            string prefix,
            string informationID,
            string name,
            HardwareTextKey category,
            HardwareInformationKind kind,
            string value,
            string rawValue = "")
        {
            result.Add(
                new HardwareInformation(
                    HardwareIDUtilities.CombineSegments(prefix, informationID),
                    name,
                    HardwareTextTranslation.GetText(category),
                    kind,
                    value,
                    rawValue));
        }

        /// <summary>
        /// Adds voltages.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="voltages">The voltages used by the operation.</param>
        /// <param name="category">The category used by the operation.</param>
        /// <param name="idPrefix">The ID prefix used by the operation.</param>
        private static void AddVoltages(
            List<IHardwareInformation> result,
            string prefix,
            IReadOnlyList<MemoryVoltageData> voltages,
            HardwareTextKey category,
            string idPrefix)
        {
            if (voltages == null || voltages.Count == 0)
            {
                return;
            }

            // Add each indexed voltage record under a stable information identifier.
            for (int i = 0; i < voltages.Count; ++i)
            {
                var voltage = voltages[i];

                Add(
                    result,
                    prefix,
                    HardwareIDUtilities.CombineSegments(idPrefix, i.ToString(CultureInfo.InvariantCulture)),
                    HardwareTextTranslation.GetText(HardwareTextKey.Voltage) + " " + (i + 1).ToString(CultureInfo.InvariantCulture),
                    category,
                    HardwareInformationKind.Text,
                    FormatVoltageData(voltage),
                    HardwareTextTranslation.GetText(HardwareTextKey.SPDByte) + " "
                        + voltage.SPDByteOffset.ToString(CultureInfo.InvariantCulture) + " "
                        + StringUtilities.FormatHex(voltage.RawByte));
            }
        }

        /// <summary>
        /// Formats capabilities.
        /// </summary>
        /// <param name="capabilities">The capabilities used by the operation.</param>
        /// <returns>The formatted capabilities text.</returns>
        private static string FormatCapabilities(MemoryVoltageCapability capabilities)
        {
            var values = new List<string>();

            AddCapability(values, capabilities, MemoryVoltageCapability.Nominal , HardwareTextKey.Nominal );
            AddCapability(values, capabilities, MemoryVoltageCapability.Operable, HardwareTextKey.Operable);
            AddCapability(values, capabilities, MemoryVoltageCapability.Endurant, HardwareTextKey.Endurant);
            AddCapability(values, capabilities, MemoryVoltageCapability.Present , HardwareTextKey.Present );

            return string.Join(", ", values.ToArray());
        }

        /// <summary>
        /// Formats profile details.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>The formatted profile details text.</returns>
        private static string FormatProfileDetails(MemoryExtensionProfile profile)
        {
            // Extension formats expose different optional metadata. Build a compact list from only the fields that were
            // actually present instead of emitting placeholders for another profile format.
            var values = new List<string>();

            if (profile.HasASCIISignature)
            {
                values.Add(
                    HardwareTextTranslation.GetText(HardwareTextKey.ASCIISignature)
                    + ": 0x"
                    + profile.Offset.ToString("X3", CultureInfo.InvariantCulture));
            }

            if (profile.PMICCount.HasValue)
            {
                values.Add(
                    HardwareTextTranslation.GetText(HardwareTextKey.PMICCount)
                    + ": "
                    + profile.PMICCount.Value.ToString(CultureInfo.InvariantCulture));
            }

            if (profile.PMICVoltageStepMillivolts.HasValue)
            {
                values.Add(
                    HardwareTextTranslation.GetText(HardwareTextKey.PMICVoltageStepSize)
                    + ": "
                    + profile.PMICVoltageStepMillivolts.Value.ToString(CultureInfo.InvariantCulture)
                    + " "
                    + HardwareUnits.Millivolts);
            }

            if (profile.ProfileFlags.HasValue)
            {
                values.Add(
                    HardwareTextTranslation.GetText(HardwareTextKey.ProfileFlags)
                    + ": "
                    + StringUtilities.FormatHex(profile.ProfileFlags.Value));
            }

            if (profile.TimingFlags.HasValue)
            {
                values.Add(
                    HardwareTextTranslation.GetText(HardwareTextKey.TimingFlags)
                    + ": "
                    + StringUtilities.FormatHex(profile.TimingFlags.Value));
            }

            return string.Join("; ", values.ToArray());
        }

        /// <summary>
        /// Formats profile name.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>The formatted profile name text.</returns>
        private static string FormatProfileName(MemoryExtensionProfile profile)
        {
            var value = profile.ProfileKind
                + " "
                + HardwareTextTranslation.GetText(HardwareTextKey.Profile);

            if (profile.ProfileIndex.HasValue)
            {
                value += " " + profile.ProfileIndex.Value.ToString(CultureInfo.InvariantCulture);
            }

            if (!string.IsNullOrWhiteSpace(profile.Revision))
            {
                value += " " + profile.Revision;
            }

            return value;
        }

        /// <summary>
        /// Formats rail.
        /// </summary>
        /// <param name="rail">The rail used by the operation.</param>
        /// <returns>The formatted rail text.</returns>
        private static string FormatRail(MemoryVoltageRail rail)
        {
            switch (rail)
            {
                case MemoryVoltageRail.MemoryController:
                    return HardwareTextTranslation.GetText(HardwareTextKey.MemoryController);

                case MemoryVoltageRail.Unknown:
                    return HardwareTextTranslation.GetText(HardwareTextKey.Unknown);

                default:
                    return rail.ToString();
            }
        }

        /// <summary>
        /// Formats voltage data.
        /// </summary>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <returns>The formatted voltage data text.</returns>
        private static string FormatVoltageData(MemoryVoltageData voltage)
        {
            if (voltage.DataKind == MemoryVoltageDataKind.RegulatorSourcing)
            {
                var name = HardwareTextTranslation.GetText(HardwareTextKey.VoltageRegulator)
                    + " "
                    + voltage.RegulatorIndex.GetValueOrDefault().ToString(CultureInfo.InvariantCulture);

                var suppliedRails = voltage.SuppliedRails.Count == 0
                    ? HardwareTextTranslation.GetText(HardwareTextKey.Present)
                    : string.Join(", ", voltage.SuppliedRails.Select(FormatRail).ToArray());

                return name + ": " + suppliedRails;
            }

            var capabilities = FormatCapabilities(voltage.Capabilities);
            var value        = FormatRail(voltage.Rail) + " " + FormatNullableVoltage(voltage.VoltageVolts);

            return string.IsNullOrWhiteSpace(capabilities)
                 ? value
                 : value + ": " + capabilities;
        }

        /// <summary>
        /// Formats voltage summary.
        /// </summary>
        /// <param name="voltages">The voltages used by the operation.</param>
        /// <returns>The formatted voltage summary text.</returns>
        private static string FormatVoltageSummary(IReadOnlyList<MemoryVoltageData> voltages)
        {
            if (voltages == null || voltages.Count == 0)
            {
                return string.Empty;
            }

            return string.Join(
                "; ",
                voltages
                    .Where(voltage => voltage.DataKind == MemoryVoltageDataKind.Voltage)
                    .Select(FormatVoltageData)
                    .ToArray());
        }

        /// <summary>
        /// Adds capability.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="capabilities">The capabilities used by the operation.</param>
        /// <param name="capability">The capability used by the operation.</param>
        /// <param name="textKey">The text key used by the operation.</param>
        private static void AddCapability(
            List<string> values,
            MemoryVoltageCapability capabilities,
            MemoryVoltageCapability capability,
            HardwareTextKey textKey)
        {
            if ((capabilities & capability) != 0)
            {
                values.Add(HardwareTextTranslation.GetText(textKey));
            }
        }

        /// <summary>
        /// Adds timings.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="timings">The timings used by the operation.</param>
        private static void AddTimings(List<IHardwareInformation> result, string prefix, MemoryTimingData timings)
        {
            if (timings == null)
            {
                return;
            }

            // Time-base entries explain how the raw SPD fields were converted and therefore precede the derived timings
            // in the report.
            AddTiming(result, prefix, HardwareTextKey.MediumTimeBase  , timings.MediumTimeBaseNanoseconds  );
            AddTiming(result, prefix, HardwareTextKey.FineTimeBase    , timings.FineTimeBaseNanoseconds    );
            AddTiming(result, prefix, HardwareTextKey.MinimumCycleTime, timings.MinimumCycleTimeNanoseconds);
            AddTiming(result, prefix, HardwareTextKey.MaximumCycleTime, timings.MaximumCycleTimeNanoseconds);

            if (timings.CASLatenciesSupported != null && timings.CASLatenciesSupported.Count > 0)
            {
                // CAS latency is a discrete supported set rather than a duration, so render it as CL labels instead of
                // passing it through the nanosecond helper used below.
                Add(
                    result,
                    prefix,
                    HardwareTextKey.CASLatenciesSupported,
                    HardwareTextKey.Timings,
                    HardwareInformationKind.Text,
                    string.Join(
                        ", ",
                        timings.CASLatenciesSupported
                            .Select(value => "CL" + value.ToString(CultureInfo.InvariantCulture))
                            .ToArray()));
            }

            // AddTiming suppresses absent values, allowing the same ordered report layout to cover DDR3, DDR4, and DDR5
            // even though each generation defines a different subset of delays.
            AddTiming(result, prefix, HardwareTextKey.MinimumCASLatencyTime                                    , timings.MinimumCASLatencyTimeNanoseconds                                    );
            AddTiming(result, prefix, HardwareTextKey.MinimumWriteRecoveryTime                                 , timings.MinimumWriteRecoveryTimeNanoseconds                                 );
            AddTiming(result, prefix, HardwareTextKey.MinimumRASToCASDelayTime                                 , timings.MinimumRASToCASDelayTimeNanoseconds                                 );
            AddTiming(result, prefix, HardwareTextKey.MinimumActivateToActivateDelayTime                       , timings.MinimumActivateToActivateDelayTimeNanoseconds                       );
            AddTiming(result, prefix, HardwareTextKey.MinimumRowPrechargeDelayTime                             , timings.MinimumRowPrechargeDelayTimeNanoseconds                             );
            AddTiming(result, prefix, HardwareTextKey.MinimumActiveToPrechargeDelayTime                        , timings.MinimumActiveToPrechargeDelayTimeNanoseconds                        );
            AddTiming(result, prefix, HardwareTextKey.MinimumActiveToActiveRefreshDelayTime                    , timings.MinimumActiveToActiveRefreshDelayTimeNanoseconds                    );
            AddTiming(result, prefix, HardwareTextKey.MinimumRefreshRecoveryDelayTime                          , timings.MinimumRefreshRecoveryDelayTimeNanoseconds                          );
            AddTiming(result, prefix, HardwareTextKey.MinimumRefreshRecoveryDelayTime1                         , timings.MinimumRefreshRecoveryDelayTime1Nanoseconds                         );
            AddTiming(result, prefix, HardwareTextKey.MinimumRefreshRecoveryDelayTime2                         , timings.MinimumRefreshRecoveryDelayTime2Nanoseconds                         );
            AddTiming(result, prefix, HardwareTextKey.MinimumRefreshRecoveryDelayTime4                         , timings.MinimumRefreshRecoveryDelayTime4Nanoseconds                         );
            AddTiming(result, prefix, HardwareTextKey.MinimumWriteToReadTime                                   , timings.MinimumWriteToReadTimeNanoseconds                                   );
            AddTiming(result, prefix, HardwareTextKey.MinimumReadToPrechargeTime                               , timings.MinimumReadToPrechargeTimeNanoseconds                               );
            AddTiming(result, prefix, HardwareTextKey.MinimumFourActivateWindowTime                            , timings.MinimumFourActivateWindowTimeNanoseconds                            );
            AddTiming(result, prefix, HardwareTextKey.MinimumActivateToActivateDelayDifferentBankGroup         , timings.MinimumActivateToActivateDelayDifferentBankGroupNanoseconds         );
            AddTiming(result, prefix, HardwareTextKey.MinimumActivateToActivateDelaySameBankGroup              , timings.MinimumActivateToActivateDelaySameBankGroupNanoseconds              );
            AddTiming(result, prefix, HardwareTextKey.MinimumCASToCASDelaySameBankGroup                        , timings.MinimumCASToCASDelaySameBankGroupNanoseconds                        );
            AddTiming(result, prefix, HardwareTextKey.MinimumWriteToReadTimeDifferentBankGroup                 , timings.MinimumWriteToReadTimeDifferentBankGroupNanoseconds                 );
            AddTiming(result, prefix, HardwareTextKey.MinimumWriteToReadTimeSameBankGroup                      , timings.MinimumWriteToReadTimeSameBankGroupNanoseconds                      );
            AddTiming(result, prefix, HardwareTextKey.SameBankRefreshRecoveryTime                              , timings.SameBankRefreshRecoveryTimeNanoseconds                              );
            AddTiming(result, prefix, HardwareTextKey.NormalRefreshRecoveryTime3DSDifferentLogicalRank         , timings.NormalRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds         );
            AddTiming(result, prefix, HardwareTextKey.FineGranularityRefreshRecoveryTime3DSDifferentLogicalRank, timings.FineGranularityRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds);
            AddTiming(result, prefix, HardwareTextKey.SameBankRefreshRecoveryTime3DSDifferentLogicalRank       , timings.SameBankRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds       );
        }

        /// <summary>
        /// Adds timing.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to use for add timing.</param>
        private static void AddTiming(List<IHardwareInformation> result, string prefix, HardwareTextKey name, decimal? value)
        {
            if (!value.HasValue)
            {
                return;
            }

            Add(
                result,
                prefix,
                name,
                HardwareTextKey.Timings,
                HardwareInformationKind.Number,
                FormatTiming(value.Value),
                value.Value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Formats nullable voltage.
        /// </summary>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <returns>The formatted nullable voltage text.</returns>
        private static string FormatNullableVoltage(double? voltage)
        {
            return voltage.HasValue
                 ? voltage.Value.ToString("0.##", CultureInfo.InvariantCulture) + " " + HardwareUnits.Volts
                 : string.Empty;
        }

        /// <summary>
        /// Formats timing.
        /// </summary>
        /// <param name="value">The value to use for format timing.</param>
        /// <returns>The formatted timing text.</returns>
        private static string FormatTiming(decimal value)
        {
            return value.ToString("0.##########", CultureInfo.InvariantCulture) + " " + HardwareUnits.Nanoseconds;
        }

        #endregion
    }
}
