// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Identifies a GPU telemetry source supplied by the operating system or vendor library.
    /// </summary>
    internal enum GPUPlatformReaderKind
    {
        /// <summary>
        /// AMD Display Library telemetry.
        /// </summary>
        Amd,

        /// <summary>
        /// Linux hwmon telemetry.
        /// </summary>
        Hwmon,

        /// <summary>
        /// Intel Graphics Control Library telemetry.
        /// </summary>
        Intel,

        /// <summary>
        /// Intel Level Zero system management telemetry.
        /// </summary>
        IntelSystemManagement,

        /// <summary>
        /// NVIDIA NVAPI telemetry.
        /// </summary>
        Nvidia,

        /// <summary>
        /// NVIDIA Management Library telemetry.
        /// </summary>
        NvidiaManagement,

        /// <summary>
        /// Windows GPU performance counters.
        /// </summary>
        Windows,
    }
}
