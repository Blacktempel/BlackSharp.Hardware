// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Parses platform data into NVMe SMART log values.
    /// </summary>
    public static class NvmeSmartLogParser
    {
        #region Fields

        /// <summary>
        /// The byte count of the SMART log prefix that contains the base health fields.
        /// </summary>
        internal const int MinimumDataLength = 192;

        #endregion

        #region Public

        /// <summary>
        /// Processes apply for the NVMe SMART log component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="smartLogData">The SMART log data used by the operation.</param>
        public static void Apply(StorageDevice device, byte[] smartLogData)
        {
            ApplySmartLog(device, smartLogData);
        }

        /// <summary>
        /// Applies SMART log.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="smartLogData">The SMART log data used by the operation.</param>
        public static void ApplySmartLog(StorageDevice device, byte[] smartLogData)
        {
            if (device == null || smartLogData == null || smartLogData.Length < MinimumDataLength)
            {
                return;
            }

            device.SupportsSmart   = true;
            device.SmartAttributes = BuildSmartAttributes(smartLogData);
        }

        #endregion

        #region Private

        /// <summary>
        /// Builds SMART attributes.
        /// </summary>
        /// <param name="smartLogData">The SMART log data used by the operation.</param>
        /// <returns>The constructed SMART attributes entries.</returns>
        private static List<SmartAttributeEntry> BuildSmartAttributes(byte[] smartLogData)
        {
            var attributes = new List<SmartAttributeEntry>();

            // Offsets below follow the fixed NVMe health-information log layout. Preserve the
            // native counters as raw values and derive normalized health only where meaningful.
            AddAttribute(attributes, NvmeSmartAttributeIDs.CriticalWarning           , smartLogData[0]                       , smartLogData[0], 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.CompositeTemperature      , smartLogData.ToUInt16LittleEndian(1)  , 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.AvailableSpare            , smartLogData[3]                       , smartLogData[3], 0, smartLogData[4]);
            AddAttribute(attributes, NvmeSmartAttributeIDs.AvailableSpareThreshold   , smartLogData[4]                       , smartLogData[4], 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.PercentageUsed            , smartLogData[5]                       , smartLogData[5], 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.DataUnitsRead             , smartLogData.ToUInt64LittleEndian( 32), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.DataUnitsWritten          , smartLogData.ToUInt64LittleEndian( 48), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.HostReadCommands          , smartLogData.ToUInt64LittleEndian( 64), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.HostWriteCommands         , smartLogData.ToUInt64LittleEndian( 80), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.ControllerBusyTime        , smartLogData.ToUInt64LittleEndian( 96), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.PowerCycles               , smartLogData.ToUInt64LittleEndian(112), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.PowerOnHours              , smartLogData.ToUInt64LittleEndian(128), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.UnsafeShutdowns           , smartLogData.ToUInt64LittleEndian(144), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.MediaErrors               , smartLogData.ToUInt64LittleEndian(160), 0              , 0, 0              );
            AddAttribute(attributes, NvmeSmartAttributeIDs.ErrorInformationLogEntries, smartLogData.ToUInt64LittleEndian(176), 0              , 0, 0              );

            if (smartLogData.Length >= 200)
            {
                // Older or truncated transports may omit the optional temperature-duration tail.
                AddAttribute(attributes, NvmeSmartAttributeIDs.WarningCompositeTemperatureTime , smartLogData.ToUInt32LittleEndian(192), 0, 0, 0);
                AddAttribute(attributes, NvmeSmartAttributeIDs.CriticalCompositeTemperatureTime, smartLogData.ToUInt32LittleEndian(196), 0, 0, 0);
            }

            if (smartLogData.Length >= 216)
            {
                // The eight optional temperature sensors occupy consecutive little-endian words.
                for (int sensorIndex = 0; sensorIndex < 8; ++sensorIndex)
                {
                    AddAttribute(attributes, (byte)(NvmeSmartAttributeIDs.TemperatureSensor1 + sensorIndex), smartLogData.ToUInt16LittleEndian(200 + sensorIndex * 2), 0, 0, 0);
                }
            }

            if (smartLogData.Length >= 232)
            {
                AddAttribute(attributes, NvmeSmartAttributeIDs.ThermalManagementTemperature1TransitionCount, smartLogData.ToUInt32LittleEndian(216), 0, 0, 0);
                AddAttribute(attributes, NvmeSmartAttributeIDs.ThermalManagementTemperature2TransitionCount, smartLogData.ToUInt32LittleEndian(220), 0, 0, 0);
                AddAttribute(attributes, NvmeSmartAttributeIDs.TotalTimeThermalManagementTemperature1      , smartLogData.ToUInt32LittleEndian(224), 0, 0, 0);
                AddAttribute(attributes, NvmeSmartAttributeIDs.TotalTimeThermalManagementTemperature2      , smartLogData.ToUInt32LittleEndian(228), 0, 0, 0);
            }

            return attributes;
        }

        /// <summary>
        /// Adds attribute.
        /// </summary>
        /// <param name="attributes">The attributes used by the operation.</param>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="currentValue">The current value used by the operation.</param>
        /// <param name="worstValue">The worst value used by the operation.</param>
        /// <param name="thresholdValue">The threshold value used by the operation.</param>
        private static void AddAttribute(List<SmartAttributeEntry> attributes, byte id, ulong rawValue, byte currentValue, byte worstValue, byte thresholdValue)
        {
            var entry = new SmartAttributeEntry();

            entry.ID             = id;
            entry.StatusFlags    = 0;
            entry.CurrentValue   = currentValue;
            entry.WorstValue     = worstValue;
            entry.RawValue       = rawValue;
            entry.ThresholdValue = thresholdValue;

            attributes.Add(entry);
        }

        #endregion
    }
}
