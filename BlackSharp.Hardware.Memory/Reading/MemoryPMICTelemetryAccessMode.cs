// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Defines the supported memory PMIC telemetry access mode values.
    /// </summary>
    public enum MemoryPMICTelemetryAccessMode
    {
        /// <summary>
        /// Identifies the disabled memory PMIC telemetry access mode option.
        /// </summary>
        Disabled                    = 0,

        /// <summary>
        /// Identifies the read only configured registers memory PMIC telemetry access mode option.
        /// </summary>
        ReadOnlyConfiguredRegisters = 1,

        /// <summary>
        /// Identifies the active telemetry memory PMIC telemetry access mode option.
        /// </summary>
        ActiveTelemetry             = 2,
    }
}
