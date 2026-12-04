// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel system management temperature sensor type values.
    /// </summary>
    internal enum IntelSystemManagementTemperatureSensorType
    {
        /// <summary>
        /// Identifies the global Intel system management temperature sensor type option.
        /// </summary>
        Global           = 0,

        /// <summary>
        /// Identifies the GPU Intel system management temperature sensor type option.
        /// </summary>
        Gpu              = 1,

        /// <summary>
        /// Identifies the memory Intel system management temperature sensor type option.
        /// </summary>
        Memory           = 2,

        /// <summary>
        /// Identifies the global min Intel system management temperature sensor type option.
        /// </summary>
        GlobalMin        = 3,

        /// <summary>
        /// Identifies the GPU min Intel system management temperature sensor type option.
        /// </summary>
        GpuMin           = 4,

        /// <summary>
        /// Identifies the memory min Intel system management temperature sensor type option.
        /// </summary>
        MemoryMin        = 5,

        /// <summary>
        /// Identifies the GPU board Intel system management temperature sensor type option.
        /// </summary>
        GpuBoard         = 6,

        /// <summary>
        /// Identifies the GPU board min Intel system management temperature sensor type option.
        /// </summary>
        GpuBoardMin      = 7,

        /// <summary>
        /// Identifies the voltage regulator Intel system management temperature sensor type option.
        /// </summary>
        VoltageRegulator = 8,

        /// <summary>
        /// Indicates that the Intel system management temperature sensor type value could not be determined.
        /// </summary>
        Unknown          = -1,
    }
}
