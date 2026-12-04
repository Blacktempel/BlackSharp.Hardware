// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the NVMe SMART attribute IDs implementation used by the hardware monitoring system.
    /// </summary>
    internal static class NvmeSmartAttributeIDs
    {
        #region Fields

        /// <summary>
        /// Defines the fixed critical warning value used by this component.
        /// </summary>
        internal const byte CriticalWarning                              = 0xE0;

        /// <summary>
        /// Defines the fixed composite temperature value used by this component.
        /// </summary>
        internal const byte CompositeTemperature                         = 0xE1;

        /// <summary>
        /// Defines the fixed available spare value used by this component.
        /// </summary>
        internal const byte AvailableSpare                               = 0xE2;

        /// <summary>
        /// Defines the fixed available spare threshold value used by this component.
        /// </summary>
        internal const byte AvailableSpareThreshold                      = 0xE3;

        /// <summary>
        /// Defines the fixed percentage used value used by this component.
        /// </summary>
        internal const byte PercentageUsed                               = 0xE4;

        /// <summary>
        /// Defines the fixed data units read value used by this component.
        /// </summary>
        internal const byte DataUnitsRead                                = 0xE5;

        /// <summary>
        /// Defines the fixed data units written value used by this component.
        /// </summary>
        internal const byte DataUnitsWritten                             = 0xE6;

        /// <summary>
        /// Defines the fixed host read commands value used by this component.
        /// </summary>
        internal const byte HostReadCommands                             = 0xE7;

        /// <summary>
        /// Defines the fixed host write commands value used by this component.
        /// </summary>
        internal const byte HostWriteCommands                            = 0xE8;

        /// <summary>
        /// Defines the fixed controller busy time value used by this component.
        /// </summary>
        internal const byte ControllerBusyTime                           = 0xE9;

        /// <summary>
        /// Defines the fixed power cycles value used by this component.
        /// </summary>
        internal const byte PowerCycles                                  = 0xEA;

        /// <summary>
        /// Defines the fixed power on hours value used by this component.
        /// </summary>
        internal const byte PowerOnHours                                 = 0xEB;

        /// <summary>
        /// Defines the fixed unsafe shutdowns value used by this component.
        /// </summary>
        internal const byte UnsafeShutdowns                              = 0xEC;

        /// <summary>
        /// Defines the fixed media errors value used by this component.
        /// </summary>
        internal const byte MediaErrors                                  = 0xED;

        /// <summary>
        /// Defines the fixed error information log entries value used by this component.
        /// </summary>
        internal const byte ErrorInformationLogEntries                   = 0xEE;

        /// <summary>
        /// Defines the fixed warning composite temperature time value used by this component.
        /// </summary>
        internal const byte WarningCompositeTemperatureTime              = 0xEF;

        /// <summary>
        /// Defines the fixed critical composite temperature time value used by this component.
        /// </summary>
        internal const byte CriticalCompositeTemperatureTime             = 0xF0;

        /// <summary>
        /// Defines the fixed temperature sensor 1 value used by this component.
        /// </summary>
        internal const byte TemperatureSensor1                           = 0xF1;

        /// <summary>
        /// Defines the expected size of thermal management temperature 1 transition count.
        /// </summary>
        internal const byte ThermalManagementTemperature1TransitionCount = 0xF9;

        /// <summary>
        /// Defines the expected size of thermal management temperature 2 transition count.
        /// </summary>
        internal const byte ThermalManagementTemperature2TransitionCount = 0xFA;

        /// <summary>
        /// Defines the fixed total time thermal management temperature 1 value used by this component.
        /// </summary>
        internal const byte TotalTimeThermalManagementTemperature1       = 0xFB;

        /// <summary>
        /// Defines the fixed total time thermal management temperature 2 value used by this component.
        /// </summary>
        internal const byte TotalTimeThermalManagementTemperature2       = 0xFC;

        #endregion
    }
}
