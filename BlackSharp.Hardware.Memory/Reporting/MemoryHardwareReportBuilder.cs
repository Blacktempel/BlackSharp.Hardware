// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Models;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Memory.Reporting
{
    /// <summary>
    /// Provides the memory hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class MemoryHardwareReportBuilder
    {
        #region Fields

        /// <summary>
        /// Defines the fixed dump row width value used by this component.
        /// </summary>
        private const int DumpRowWidth = 16;

        #endregion

        #region Public

        /// <summary>
        /// Processes build for the memory hardware report builder component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <returns>The value produced by build.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="snapshot"/> is <see langword="null"/>.
        /// </exception>
        public static string Build(MemoryModuleSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var builder = new StringBuilder();

            builder.AppendLine("Memory");

            var location = snapshot.Location;

            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryModuleLocation.SlotIndex) + ": " + location.SlotIndex.ToString(CultureInfo.InvariantCulture));

            if (location.AccessPath == null)
            {
                StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryModuleLocation.SMBusControllerIndex) + ": " + location.SMBusControllerIndex.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryModuleLocation.SlotName  ) + ": " + location.SlotName  );
                StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryModuleLocation.AccessPath) + ": " + location.AccessPath);
            }

            StringBuilderUtilities.AppendLine(builder, 1, nameof(MemoryModuleLocation.SPDAddress) + ": 0x" + location.SPDAddress.ToString("X2", CultureInfo.InvariantCulture));

            AppendPMICLocations(builder, snapshot.Location.PMICLocations, 1);

            AppendSPDData(builder, snapshot, 1);

            return builder.ToString();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Appends a hexadecimal dump of the SPD bytes.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="SPD">The SPD used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        internal static void AppendSPDDump(StringBuilder builder, byte[] SPD, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, "SPDDump");

            // Format the SPD image as fixed-width hexadecimal rows with stable byte offsets.
            for (int rowStart = 0; rowStart < SPD.Length; rowStart += DumpRowWidth)
            {
                builder.Append(' ', Math.Max(0, indentationLevel + 1) * 2);
                builder.Append(rowStart.ToString("X4", CultureInfo.InvariantCulture));
                builder.Append(':');

                var rowLength = Math.Min(DumpRowWidth, SPD.Length - rowStart);

                // Append every byte belonging to the current dump row in two-digit hexadecimal form.
                for (int i = 0; i < rowLength; ++i)
                {
                    builder.Append(' ');
                    builder.Append(SPD[rowStart + i].ToString("X2", CultureInfo.InvariantCulture));
                }

                builder.AppendLine();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Appends decoded SPD data, telemetry and the raw dump.
        /// </summary>
        /// <param name="builder">The destination report.</param>
        /// <param name="snapshot">The module snapshot to format.</param>
        /// <param name="indentationLevel">The report indentation level.</param>
        private static void AppendSPDData(StringBuilder builder, MemoryModuleSnapshot snapshot, int indentationLevel)
        {
            var data             = snapshot.StaticData;
            var volatileData     = snapshot.VolatileData;
            var hasThermalSensor = snapshot.GetThermalCapability();

            // Emit decoded identity first, followed by progressively more detailed timing and telemetry sections. This
            // keeps the common diagnostic path readable without discarding the underlying evidence.
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryModuleSnapshot.MemoryType    ) + ": " + snapshot.MemoryType                       );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.SPDRevision       ) + ": " + data.SPDRevision                          );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.ModuleType        ) + ": " + data.ModuleType                           );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.ModuleManufacturer) + ": " + data.ModuleManufacturer                   );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.ModulePartNumber  ) + ": " + data.ModulePartNumber                     );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.ModuleSerialNumber) + ": " + data.ModuleSerialNumber                   );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.DRAMManufacturer  ) + ": " + data.DRAMManufacturer                     );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.CapacityGB        ) + ": " + FormatNullableNumber(data.CapacityGB)     );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.HasThermalSensor  ) + ": " + FormatNullableBoolean(hasThermalSensor)   );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.BaseCRC           ) + ": " + data.BaseCRC                              );
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.BaseCRCValid      ) + ": " + FormatNullableBoolean(data.BaseCRCValid)  );

            AppendVoltages(builder, data.Voltages, indentationLevel);

            AppendTimingData(builder, data.SDRAMTimings, indentationLevel);

            AppendVolatileData(builder, volatileData, indentationLevel);

            AppendExtensionProfiles(builder, data.ExtensionProfiles, indentationLevel);

            AppendSPDFields(builder, data.SPDFields, indentationLevel);

            // Keep the raw dump last because it is large but essential when a decoder or vendor extension is incomplete.
            AppendSPDDump(builder, snapshot.DumpSPD(), indentationLevel);
        }

        /// <summary>
        /// Processes append extension profiles for the memory hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendExtensionProfiles(
            StringBuilder builder,
            IReadOnlyList<MemoryExtensionProfile> profiles,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.ExtensionProfiles));

            if (profiles == null || profiles.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(empty)");

                return;
            }

            // Render every decoded extension profile with its revision, capabilities and timing metadata.
            foreach (var profile in profiles)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Profile"                                                                                                                     );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.ProfileKind              ) + ": "   + profile.ProfileKind                                         );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.ProfileIndex             ) + ": "   + FormatNullableInteger(profile.ProfileIndex                 ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.Offset                   ) + ": 0x" + profile.Offset.ToString("X3", CultureInfo.InvariantCulture ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.Revision                 ) + ": "   + profile.Revision                                            );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.HasASCIISignature        ) + ": "   + profile.HasASCIISignature                                   );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.PMICCount                ) + ": "   + FormatNullableInteger(profile.PMICCount                    ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.PMICVoltageStepMillivolts) + ": "   + FormatNullableInteger(profile.PMICVoltageStepMillivolts    ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.ProfileFlags             ) + ": "   + FormatNullableByte(profile.ProfileFlags                    ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryExtensionProfile.TimingFlags              ) + ": "   + FormatNullableByte(profile.TimingFlags                     ));

                AppendVoltages(builder, profile.Voltages, indentationLevel + 2);
            }
        }

        /// <summary>
        /// Processes append SPD fields for the memory hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendSPDFields(StringBuilder builder, IReadOnlyList<MemorySPDField> fields, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.SPDFields));

            if (fields == null || fields.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(empty)");

                return;
            }

            // Render each decoded SPD field together with its raw bytes and invariant labels.
            foreach (var field in fields)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Field"                                                                                           );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemorySPDField.Offset  ) + ": 0x" + field.Offset.ToString("X3", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemorySPDField.Length  ) + ": "   + field.Length.ToString(CultureInfo.InvariantCulture      ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemorySPDField.Category) + ": "   + field.InvariantCategory                                  );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemorySPDField.Name    ) + ": "   + field.InvariantName                                      );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemorySPDField.Value   ) + ": "   + field.Value                                              );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemorySPDField.RawValue) + ": "   + field.RawValue                                           );
            }
        }

        /// <summary>
        /// Processes append timing data for the memory hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="timings">The timings used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendTimingData(StringBuilder builder, MemoryTimingData timings, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.SDRAMTimings));

            // Emit every decoded SPD timing independently; nullable formatting preserves the
            // difference between an unsupported field and a numeric zero.
            if (timings == null)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(null)");

                return;
            }

            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MediumTimeBaseNanoseconds                                           ) + ": " + FormatNullableDecimal(timings.MediumTimeBaseNanoseconds                                            ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.FineTimeBaseNanoseconds                                             ) + ": " + FormatNullableDecimal(timings.FineTimeBaseNanoseconds                                              ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumCycleTimeNanoseconds                                         ) + ": " + FormatNullableDecimal(timings.MinimumCycleTimeNanoseconds                                          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MaximumCycleTimeNanoseconds                                         ) + ": " + FormatNullableDecimal(timings.MaximumCycleTimeNanoseconds                                          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.CASLatenciesSupported                                               ) + ": " + FormatIntList(timings.CASLatenciesSupported                                                        ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumCASLatencyTimeNanoseconds                                    ) + ": " + FormatNullableDecimal(timings.MinimumCASLatencyTimeNanoseconds                                     ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumWriteRecoveryTimeNanoseconds                                 ) + ": " + FormatNullableDecimal(timings.MinimumWriteRecoveryTimeNanoseconds                                  ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumRASToCASDelayTimeNanoseconds                                 ) + ": " + FormatNullableDecimal(timings.MinimumRASToCASDelayTimeNanoseconds                                  ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumActivateToActivateDelayTimeNanoseconds                       ) + ": " + FormatNullableDecimal(timings.MinimumActivateToActivateDelayTimeNanoseconds                        ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumRowPrechargeDelayTimeNanoseconds                             ) + ": " + FormatNullableDecimal(timings.MinimumRowPrechargeDelayTimeNanoseconds                              ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumActiveToPrechargeDelayTimeNanoseconds                        ) + ": " + FormatNullableDecimal(timings.MinimumActiveToPrechargeDelayTimeNanoseconds                         ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumActiveToActiveRefreshDelayTimeNanoseconds                    ) + ": " + FormatNullableDecimal(timings.MinimumActiveToActiveRefreshDelayTimeNanoseconds                     ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumRefreshRecoveryDelayTimeNanoseconds                          ) + ": " + FormatNullableDecimal(timings.MinimumRefreshRecoveryDelayTimeNanoseconds                           ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumRefreshRecoveryDelayTime1Nanoseconds                         ) + ": " + FormatNullableDecimal(timings.MinimumRefreshRecoveryDelayTime1Nanoseconds                          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumRefreshRecoveryDelayTime2Nanoseconds                         ) + ": " + FormatNullableDecimal(timings.MinimumRefreshRecoveryDelayTime2Nanoseconds                          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumRefreshRecoveryDelayTime4Nanoseconds                         ) + ": " + FormatNullableDecimal(timings.MinimumRefreshRecoveryDelayTime4Nanoseconds                          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumWriteToReadTimeNanoseconds                                   ) + ": " + FormatNullableDecimal(timings.MinimumWriteToReadTimeNanoseconds                                    ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumReadToPrechargeTimeNanoseconds                               ) + ": " + FormatNullableDecimal(timings.MinimumReadToPrechargeTimeNanoseconds                                ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumFourActivateWindowTimeNanoseconds                            ) + ": " + FormatNullableDecimal(timings.MinimumFourActivateWindowTimeNanoseconds                             ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumActivateToActivateDelayDifferentBankGroupNanoseconds         ) + ": " + FormatNullableDecimal(timings.MinimumActivateToActivateDelayDifferentBankGroupNanoseconds          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumActivateToActivateDelaySameBankGroupNanoseconds              ) + ": " + FormatNullableDecimal(timings.MinimumActivateToActivateDelaySameBankGroupNanoseconds               ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumCASToCASDelaySameBankGroupNanoseconds                        ) + ": " + FormatNullableDecimal(timings.MinimumCASToCASDelaySameBankGroupNanoseconds                         ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumWriteToReadTimeDifferentBankGroupNanoseconds                 ) + ": " + FormatNullableDecimal(timings.MinimumWriteToReadTimeDifferentBankGroupNanoseconds                  ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.MinimumWriteToReadTimeSameBankGroupNanoseconds                      ) + ": " + FormatNullableDecimal(timings.MinimumWriteToReadTimeSameBankGroupNanoseconds                       ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.SameBankRefreshRecoveryTimeNanoseconds                              ) + ": " + FormatNullableDecimal(timings.SameBankRefreshRecoveryTimeNanoseconds                               ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.NormalRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds         ) + ": " + FormatNullableDecimal(timings.NormalRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.FineGranularityRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds) + ": " + FormatNullableDecimal(timings.FineGranularityRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryTimingData.SameBankRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds       ) + ": " + FormatNullableDecimal(timings.SameBankRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds        ));
        }

        /// <summary>
        /// Processes append volatile data for the memory hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="volatileData">The volatile data used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendVolatileData(StringBuilder builder, MemoryVolatileData volatileData, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryModuleSnapshot.VolatileData));

            if (volatileData == null)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(null)");

                return;
            }

            // Keep decoded temperatures beside raw registers so support reports can validate the conversion.
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.HasThermalSensor                     ) + ": " + FormatNullableBoolean(volatileData.HasThermalSensor                                                                                     ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorEnabled                 ) + ": " + FormatNullableBoolean(volatileData.ThermalSensorEnabled                                                                                 ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.TemperatureResolutionCelsius         ) + ": " + FormatNullableNumber(volatileData.TemperatureResolutionCelsius                                                                          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.TemperatureCelsius                   ) + ": " + FormatNullableNumber(volatileData.TemperatureCelsius                                                                                    ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.RawTemperature                       ) + ": " + (volatileData.RawTemperature.HasValue ? "0x" + volatileData.RawTemperature.Value.ToString("X4", CultureInfo.InvariantCulture) : "(null)"));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorCapabilitiesRegister    ) + ": " + FormatNullableWord(volatileData.ThermalSensorCapabilitiesRegister                                                                       ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorConfigurationRegister   ) + ": " + FormatNullableWord(volatileData.ThermalSensorConfigurationRegister                                                                      ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorLowLimitCelsius         ) + ": " + FormatNullableNumber(volatileData.ThermalSensorLowLimitCelsius                                                                          ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorHighLimitCelsius        ) + ": " + FormatNullableNumber(volatileData.ThermalSensorHighLimitCelsius                                                                         ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorCriticalLimitCelsius    ) + ": " + FormatNullableNumber(volatileData.ThermalSensorCriticalLimitCelsius                                                                     ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorCriticalLowLimitCelsius ) + ": " + FormatNullableNumber(volatileData.ThermalSensorCriticalLowLimitCelsius                                                                  ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorCriticalHighLimitCelsius) + ": " + FormatNullableNumber(volatileData.ThermalSensorCriticalHighLimitCelsius                                                                 ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorManufacturerID          ) + ": " + FormatNullableWord(volatileData.ThermalSensorManufacturerID                                                                             ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorDeviceID                ) + ": " + FormatNullableWord(volatileData.ThermalSensorDeviceID                                                                                   ));
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.ThermalSensorStatus                  ) + ": " + volatileData.ThermalSensorStatus                                                                                                         );
            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.TemperatureSource                    ) + ": " + volatileData.TemperatureSource                                                                                                           );

            // PMIC telemetry is volatile module state but has its own nested channel structure.
            AppendPMICTelemetry(builder, volatileData.PMICTelemetry, indentationLevel + 1);

            StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, nameof(MemoryVolatileData.TimestampUtc) + ": " + FormatNullableDateTime(volatileData.TimestampUtc));
        }

        /// <summary>
        /// Processes append PMIC locations for the memory hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="PMICLocations">The PMIC locations used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendPMICLocations(
            StringBuilder builder,
            IReadOnlyList<MemoryPMICLocation> PMICLocations,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryModuleLocation.PMICLocations));

            if (PMICLocations == null || PMICLocations.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(empty)");

                return;
            }

            // Render the identity and presence information for every PMIC described by the module.
            foreach (var PMICLocation in PMICLocations)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- PMIC"                                                                                                          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICLocation.Index     ) + ": "   + PMICLocation.Index  .ToString(      CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICLocation.Address   ) + ": 0x" + PMICLocation.Address.ToString("X2", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICLocation.DeviceType) + ": "   + PMICLocation.DeviceType                                          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICLocation.IsPresent ) + ": "   + PMICLocation.IsPresent                                           );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICLocation.RevisionID) + ": "   + FormatNullableByte(PMICLocation.RevisionID                      ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICLocation.VendorID0 ) + ": "   + FormatNullableByte(PMICLocation.VendorID0                       ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICLocation.VendorID1 ) + ": "   + FormatNullableByte(PMICLocation.VendorID1                       ));
            }
        }

        /// <summary>
        /// Processes append PMIC telemetry for the memory hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="telemetry">The telemetry used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendPMICTelemetry(
            StringBuilder builder,
            IReadOnlyList<MemoryPMICTelemetryData> telemetry,
            int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryVolatileData.PMICTelemetry));

            if (telemetry == null || telemetry.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(empty)");

                return;
            }

            // Render every live PMIC telemetry sample with its source register and selector metadata.
            foreach (var item in telemetry)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Telemetry"                                                                                                  );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.Name      ) + ": "   + item.Name                                                );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.SensorType) + ": "   + item.SensorType                                          );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.Value     ) + ": "   + FormatNullableNumber(item.Value                         ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.Unit      ) + ": "   + item.Unit                                                );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.Address   ) + ": 0x" + item.Address.ToString("X2", CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.Register  ) + ": "   + FormatNullableWord(item.Register                        ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.Selector  ) + ": "   + FormatNullableByte(item.Selector                        ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.RawValue  ) + ": "   + FormatNullableByte(item.RawValue                        ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryPMICTelemetryData.Source    ) + ": "   + item.Source                                              );
            }
        }

        /// <summary>
        /// Processes append voltages for the memory hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="voltages">The voltages used by the operation.</param>
        /// <param name="indentationLevel">The indentation level used by the operation.</param>
        private static void AppendVoltages(StringBuilder builder, IReadOnlyList<MemoryVoltageData> voltages, int indentationLevel)
        {
            StringBuilderUtilities.AppendLine(builder, indentationLevel, nameof(MemoryStaticData.Voltages));

            if (voltages == null || voltages.Count == 0)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "(empty)");

                return;
            }

            // Render each decoded voltage record with its rail assignment and raw SPD representation.
            foreach (var voltage in voltages)
            {
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 1, "- Voltage"                                                                                                   );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.DataKind      ) + ": " + voltage.DataKind                                            );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.SPDByteOffset ) + ": " + voltage.SPDByteOffset.ToString(CultureInfo.InvariantCulture));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.Rail          ) + ": " + voltage.Rail                                                );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.VoltageVolts  ) + ": " + FormatNullableNumber(voltage.VoltageVolts                  ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.Capabilities  ) + ": " + voltage.Capabilities                                        );
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.RegulatorIndex) + ": " + FormatNullableInteger(voltage.RegulatorIndex               ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.SuppliedRails ) + ": " + FormatVoltageRails(voltage.SuppliedRails                   ));
                StringBuilderUtilities.AppendLine(builder, indentationLevel + 2, nameof(MemoryVoltageData.RawByte       ) + ": " + StringUtilities.FormatHex(voltage.RawByte                  ));
            }
        }

        /// <summary>
        /// Formats int list.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>The formatted int list text.</returns>
        private static string FormatIntList(IReadOnlyList<int> values)
        {
            if (values == null || values.Count == 0)
            {
                return "(empty)";
            }

            return string.Join(", ", values.Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray());
        }

        /// <summary>
        /// Formats nullable boolean.
        /// </summary>
        /// <param name="value">The value to use for format nullable boolean.</param>
        /// <returns>The formatted nullable boolean text.</returns>
        private static string FormatNullableBoolean(bool? value)
        {
            return value.HasValue ? value.Value.ToString() : "(null)";
        }

        /// <summary>
        /// Formats nullable date time.
        /// </summary>
        /// <param name="value">The value to use for format nullable date time.</param>
        /// <returns>The formatted nullable date time text.</returns>
        private static string FormatNullableDateTime(DateTime? value)
        {
            return StringUtilities.FormatNullableInvariant(value, "O", "(null)");
        }

        /// <summary>
        /// Formats nullable integer.
        /// </summary>
        /// <param name="value">The value to use for format nullable integer.</param>
        /// <returns>The formatted nullable integer text.</returns>
        private static string FormatNullableInteger(int? value)
        {
            return value.HasValue
                 ? value.Value.ToString(CultureInfo.InvariantCulture)
                 : "(null)";
        }

        /// <summary>
        /// Formats nullable byte.
        /// </summary>
        /// <param name="value">The value to use for format nullable byte.</param>
        /// <returns>The formatted nullable byte text.</returns>
        private static string FormatNullableByte(byte? value)
        {
            return value.HasValue
                 ? StringUtilities.FormatHex(value.Value)
                 : "(null)";
        }

        /// <summary>
        /// Formats nullable decimal.
        /// </summary>
        /// <param name="value">The value to use for format nullable decimal.</param>
        /// <returns>The formatted nullable decimal text.</returns>
        private static string FormatNullableDecimal(decimal? value)
        {
            return StringUtilities.FormatNullableInvariant(value, "0.##########", "(null)");
        }

        /// <summary>
        /// Formats nullable number.
        /// </summary>
        /// <param name="value">The value to use for format nullable number.</param>
        /// <returns>The formatted nullable number text.</returns>
        private static string FormatNullableNumber(double? value)
        {
            return StringUtilities.FormatNullableInvariant(value, "0.##########", "(null)");
        }

        /// <summary>
        /// Formats nullable word.
        /// </summary>
        /// <param name="value">The value to use for format nullable word.</param>
        /// <returns>The formatted nullable word text.</returns>
        private static string FormatNullableWord(ushort? value)
        {
            return value.HasValue
                 ? StringUtilities.FormatHex(value.Value)
                 : "(null)";
        }

        /// <summary>
        /// Formats voltage rails.
        /// </summary>
        /// <param name="rails">The rails used by the operation.</param>
        /// <returns>The formatted voltage rails text.</returns>
        private static string FormatVoltageRails(IReadOnlyList<MemoryVoltageRail> rails)
        {
            if (rails == null || rails.Count == 0)
            {
                return "(empty)";
            }

            return string.Join(", ", rails.Select(rail => rail.ToString()).ToArray());
        }

        #endregion
    }
}
