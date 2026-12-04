// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Storage.Reporting
{
    /// <summary>
    /// Provides the storage hardware report builder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class StorageHardwareReportBuilder
    {
        #region Public

        /// <summary>
        /// Processes build for the storage hardware report builder component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The value produced by build.</returns>
        public static string Build(StorageDevice device)
        {
            if (device == null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();

            builder.AppendLine("Storage");

            // Emit stable identity and live telemetry before diagnostic internals so ordinary reports remain readable
            // without hiding the controller, probe plan, or raw protocol evidence needed for troubleshooting.
            AppendDevice(builder, device);

            AppendTelemetry(builder, device);

            AppendController(builder, device.Controller);

            AppendPartitions(builder, device.Partitions);

            AppendSmartAttributes(builder, device.SmartAttributes);

            AppendProbeData(builder, device);

            // Length fields make empty and unavailable buffers distinguishable and let readers validate copied hex data.
            AppendBuffer(builder, "PredictFailureVendorData"       , device.PredictFailureVendorData         );
            AppendBuffer(builder, "NvmeIdentifyControllerData"     , device.Nvme?.IdentifyControllerData     );
            AppendBuffer(builder, "NvmeIdentifyNamespaceData"      , device.Nvme?.IdentifyNamespaceData      );
            AppendBuffer(builder, "NvmeSmartLogData"               , device.Nvme?.SmartLogData               );
            AppendBuffer(builder, "IntelNvmeIdentifyControllerData", device.Nvme?.IntelIdentifyControllerData);
            AppendBuffer(builder, "IntelNvmeSmartLogData"          , device.Nvme?.IntelSmartLogData          );

            return builder.ToString();
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes append buffer for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to use for append buffer.</param>
        private static void AppendBuffer(StringBuilder builder, string name, byte[] value)
        {
            AppendLine(builder, 1, name + "Length", (value?.Length ?? 0).ToString(CultureInfo.InvariantCulture));

            if (value == null || value.Length == 0)
            {
                return;
            }

            AppendLine(builder, 1, name, BitConverter.ToString(value).Replace("-", string.Empty));
        }

        /// <summary>
        /// Processes append controller for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="controller">The controller used by the operation.</param>
        private static void AppendController(StringBuilder builder, StorageControllerInfo controller)
        {
            if (controller == null)
            {
                return;
            }

            AppendLine(builder, 1, "Controller", string.Empty         );
            AppendLine(builder, 2, "Name"      , controller.Name      );
            AppendLine(builder, 2, "Vendor"    , controller.VendorName);
            AppendLine(builder, 2, "Device"    , controller.DeviceName);
            AppendLine(builder, 2, "Family"    , controller.Family    );
            AppendLine(builder, 2, "Service"   , controller.Service   );
            AppendLine(builder, 2, "Class"     , controller.Class     );
            AppendLine(builder, 2, "Kind"      , controller.Kind      );
            AppendLine(builder, 2, "Identifier", controller.Identifier);
            AppendLine(builder, 2, "HardwareID", controller.HardwareID);

            AppendHexLine(builder, 2, "VendorID", controller.VendorID, "X4");
            AppendHexLine(builder, 2, "DeviceID", controller.DeviceID, "X4");
            AppendHexLine(builder, 2, "Revision", controller.Revision, "X4");
        }

        /// <summary>
        /// Processes append device for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        private static void AppendDevice(StringBuilder builder, StorageDevice device)
        {
            // Keep identity, routing, capability, and capacity fields in a deterministic order so reports from two probe
            // runs can be compared line by line.
            AppendLine(builder, 1, "DisplayName"        , device.DisplayName        );
            AppendLine(builder, 1, "DeviceType"         , device.DeviceTypeLabel    );
            AppendLine(builder, 1, "Description"        , device.DeviceDescription  );
            AppendLine(builder, 1, "VendorName"         , device.VendorName         );
            AppendLine(builder, 1, "ProductName"        , device.ProductName        );
            AppendLine(builder, 1, "ProductRevision"    , device.ProductRevision    );
            AppendLine(builder, 1, "SerialNumber"       , device.SerialNumber       );
            AppendLine(builder, 1, "DevicePath"         , device.DevicePath         );
            AppendLine(builder, 1, "AlternateDevicePath", device.AlternateDevicePath);
            AppendLine(builder, 1, "DeviceInstanceID"   , device.DeviceInstanceID   );
            AppendLine(builder, 1, "ParentInstanceID"   , device.ParentInstanceID   );
            AppendLine(builder, 1, "StorageDeviceNumber", device.StorageDeviceNumber);
            AppendLine(builder, 1, "BusType"            , device.BusType            );
            AppendLine(builder, 1, "TransportKind"      , device.TransportKind      );
            AppendLine(builder, 1, "ProtocolType"       , device.SdProtocolType     );
            AppendLine(builder, 1, "ProtocolName"       , device.SdProtocolName     );
            AppendLine(builder, 1, "ProbeStrategy"      , device.ProbeStrategy      );
            AppendLine(builder, 1, "IsRemovable"        , device.IsRemovable        );
            AppendLine(builder, 1, "SupportsSmart"      , device.SupportsSmart      );
            AppendLine(builder, 1, "IsFiltered"         , device.IsFiltered         );
            AppendLine(builder, 1, "FilterReason"       , device.FilterReason       );
            AppendLine(builder, 1, "DiskSizeBytes"      , device.DiskSizeBytes      );

            AppendGigabytes(builder, 1, "CapacityGB", device.DiskSizeBytes);

            AppendLine(builder, 1, "TotalPartitionFreeSpaceBytes", device.TotalPartitionFreeSpaceBytes);

            AppendGigabytes(builder, 1, "TotalPartitionFreeSpaceGB", device.TotalPartitionFreeSpaceBytes);

            AppendLine(builder, 1, "CapacitySource"            , device.CapacitySource                                                               );
            AppendLine(builder, 1, "IsDynamicDisk"             , device.IsDynamicDisk                                                                );
            AppendLine(builder, 1, "IsOtherOperatingSystemDisk", device.IsOtherOperatingSystemDisk                                                   );
            AppendLine(builder, 1, "LastUpdatedUtc"            , device.LastUpdatedUtc?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Processes append gigabytes for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="depth">The depth used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="bytes">The bytes used by the operation.</param>
        private static void AppendGigabytes(StringBuilder builder, int depth, string name, ulong? bytes)
        {
            if (!bytes.HasValue)
            {
                return;
            }

            var gigabytes = DataUnitConverter.ToGigaByte(bytes.Value, DataUnit.Byte);

            AppendLine(builder, depth, name, gigabytes.ToString("0.##", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Processes append hex line for the storage hardware report builder component.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="depth">The depth used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to use for append hex line.</param>
        /// <param name="format">The format used by the operation.</param>
        private static void AppendHexLine<T>(
            StringBuilder builder,
            int depth,
            string name,
            T? value,
            string format)
            where T : struct, IFormattable
        {
            if (value.HasValue)
            {
                AppendLine(builder, depth, name, value.Value.ToString(format, CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// Processes append line for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="depth">The depth used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to use for append line.</param>
        private static void AppendLine(StringBuilder builder, int depth, string name, object value)
        {
            builder.Append(' ', depth * 2);

            builder.Append(name).Append(": ").AppendLine(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
        }

        /// <summary>
        /// Processes append partitions for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="partitions">The partitions used by the operation.</param>
        private static void AppendPartitions(StringBuilder builder, IReadOnlyList<StoragePartitionInfo> partitions)
        {
            var values =
                partitions ?? Array.Empty<StoragePartitionInfo>();

            AppendLine(builder, 1, "Partitions", values.Count);

            // Render every partition in on-disk order with its layout and capacity metadata.
            foreach (var partition in values
                .Where(value => value != null)
                .OrderBy(value => value.PartitionNumber))
            {
                AppendLine(builder, 2, "Partition " + partition.PartitionNumber.ToString(CultureInfo.InvariantCulture), string.Empty                             );
                AppendLine(builder, 3, "Style"                                                                        , partition.PartitionStyle                 );
                AppendLine(builder, 3, "DriveLetter"                                                                  , partition.DriveLetter                    );
                AppendLine(builder, 3, "VolumePath"                                                                   , partition.VolumePath                     );
                AppendLine(builder, 3, "GptName"                                                                      , partition.GptName                        );
                AppendLine(builder, 3, "StartingOffset"                                                               , partition.StartingOffset                 );
                AppendLine(builder, 3, "Length"                                                                       , partition.PartitionLength                );
                AppendLine(builder, 3, "AvailableFreeSpaceBytes"                                                      , partition.AvailableFreeSpaceBytes        );
                AppendLine(builder, 3, "IsServicePartition"                                                           , partition.IsServicePartition             );
                AppendLine(builder, 3, "IsDynamicDiskPartition"                                                       , partition.IsDynamicDiskPartition         );
                AppendLine(builder, 3, "IsOtherOperatingSystemPartition"                                              , partition.IsOtherOperatingSystemPartition);
            }
        }

        /// <summary>
        /// Processes append probe data for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        private static void AppendProbeData(StringBuilder builder, StorageDevice device)
        {
            var plan = device.ProbePlan;

            // The plan explains which low-level paths will be replayed on refresh; the trace records how the full probe
            // arrived at that plan.
            if (plan != null)
            {
                AppendLine(builder, 1, "ProbePlan"                     , string.Empty                                                                             );
                AppendLine(builder, 2, "IsInitialized"                 , plan.IsInitialized                                                                       );
                AppendLine(builder, 2, "Strategy"                      , plan.Strategy                                                                            );
                AppendLine(builder, 2, "ControllerFamily"              , plan.ControllerFamily                                                                    );
                AppendLine(builder, 2, "SuccessfulOperations"          , string.Join(", ", plan.SuccessfulOperationsStore ?? Array.Empty<StorageProbeOperation>()));
                AppendLine(builder, 2, "ConsecutiveRefreshFailureCount", plan.ConsecutiveRefreshFailureCount                                                      );
            }

            var trace =
                device.ProbeTrace ?? (IReadOnlyList<string>)Array.Empty<string>();

            AppendLine(builder, 1, "ProbeTrace", trace.Count);

            for (int index = 0; index < trace.Count; ++index)
            {
                AppendLine(builder, 2, "Step " + (index + 1).ToString(CultureInfo.InvariantCulture), trace[index]);
            }
        }

        /// <summary>
        /// Processes append SMART attributes for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="attributes">The attributes used by the operation.</param>
        private static void AppendSmartAttributes(StringBuilder builder, IReadOnlyList<SmartAttributeEntry> attributes)
        {
            var values =
                attributes ?? Array.Empty<SmartAttributeEntry>();

            AppendLine(builder, 1, "SmartAttributes", values.Count);

            // Render every SMART attribute in ID order with its normalized and raw state.
            foreach (var attribute in values
                .Where(value => value != null)
                .OrderBy(value => value.ID))
            {
                AppendLine(builder, 2, "0x" + attribute.ID.ToString("X2", CultureInfo.InvariantCulture), attribute.GetDisplayName(CultureInfo.InvariantCulture));
                AppendLine(builder, 3, "AttributeKey"                                                  , attribute.AttributeKey                                );
                AppendLine(builder, 3, "CurrentValue"                                                  , attribute.CurrentValue                                );
                AppendLine(builder, 3, "WorstValue"                                                    , attribute.WorstValue                                  );
                AppendLine(builder, 3, "RawValue"                                                      , attribute.RawValue                                    );
                AppendLine(builder, 3, "ThresholdValue"                                                , attribute.ThresholdValue                              );

                AppendHexLine<ushort>(builder, 3, "StatusFlags", attribute.StatusFlags, "X4");
            }
        }

        /// <summary>
        /// Processes append telemetry for the storage hardware report builder component.
        /// </summary>
        /// <param name="builder">The builder used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        private static void AppendTelemetry(StringBuilder builder, StorageDevice device)
        {
            AppendLine(builder, 1, "Telemetry"                 , string.Empty                                                                               );
            AppendLine(builder, 2, "TemperatureCelsius"        , device.Temperature                                                                         );
            AppendLine(builder, 2, "HealthPercent"             , device.Health                                                                              );
            AppendLine(builder, 2, "HealthStatus"              , device.HealthStatus                                                                        );
            AppendLine(builder, 2, "HealthStatusReason"        , StorageHealthStatusReasonReader.GetHealthStatusReason(device, CultureInfo.InvariantCulture));
            AppendLine(builder, 2, "PredictsFailure"           , device.PredictsFailure                                                                     );
            AppendLine(builder, 2, "TemperatureWarningCelsius" , device.TemperatureWarning                                                                  );
            AppendLine(builder, 2, "TemperatureCriticalCelsius", device.TemperatureCritical                                                                 );
            AppendLine(builder, 2, "HostReadsBytes"            , device.HostReads                                                                           );
            AppendLine(builder, 2, "HostWritesBytes"           , device.HostWrites                                                                          );
            AppendLine(builder, 2, "NandWritesBytes"           , device.NandWrites                                                                          );
            AppendLine(builder, 2, "BytesErased"               , device.BytesErased                                                                        );
            AppendLine(builder, 2, "WearLevelingCount"         , device.WearLevelingCount                                                                   );
            AppendLine(builder, 2, "PowerOnCount"              , device.PowerOnCount                                                                        );
            AppendLine(builder, 2, "PowerOnHours"              , device.PowerOnHours                                                                        );

            var usage = device.UsageValidation;

            if (usage != null)
            {
                string usageStatus;

                if (!usage.CanCompare)
                {
                    usageStatus = "Unavailable";
                }
                else if (usage.HasDiscrepancy)
                {
                    usageStatus = "Discrepancy";
                }
                else
                {
                    usageStatus = "NoDiscrepancy";
                }

                AppendLine(builder, 2, "UsageValidation"                 , usageStatus                       );
                AppendLine(builder, 2, "UsageValidationBaselineHours"    , usage.StandardPowerOnHours        );
                AppendLine(builder, 2, "UsageValidationFarmHours"        , usage.FarmPowerOnHours            );
                AppendLine(builder, 2, "UsageValidationStatisticsHours"  , usage.DeviceStatisticsPowerOnHours);
            }

            AppendAuthenticityValidation(builder, device.AuthenticityValidation);
        }

        /// <summary>
        /// Writes the authenticity result and the compared identity values.
        /// </summary>
        /// <param name="builder">The storage report buffer.</param>
        /// <param name="validation">The collected identity evidence, if available.</param>
        private static void AppendAuthenticityValidation(StringBuilder builder, StorageAuthenticityValidation validation)
        {
            if (validation == null)
            {
                return;
            }

            AppendLine(builder, 2, "AuthenticityValidation"      , validation.Status           );
            AppendLine(builder, 2, "AuthenticityReportedSerial"  , validation.ReportedSerial   );
            AppendLine(builder, 2, "AuthenticityFarmSerial"      , validation.FarmSerial       );
            AppendLine(builder, 2, "AuthenticityReportedFirmware", validation.ReportedFirmware );
            AppendLine(builder, 2, "AuthenticityFarmFirmware"    , validation.FarmFirmware     );

            AppendHexLine(builder, 2, "AuthenticityControllerVendorID"        , validation.ControllerVendorID        , "X4");
            AppendHexLine(builder, 2, "AuthenticityExpectedControllerVendorID", validation.ExpectedControllerVendorID, "X4");
        }

        #endregion
    }
}
