// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Describes the outcome of an NVIDIA temperature request.
    /// </summary>
    internal enum NvidiaGpuTemperatureReadResult
    {
        /// <summary>
        /// The request provided no temperature data.
        /// </summary>
        Unavailable,

        /// <summary>
        /// The request returned a temperature sample.
        /// </summary>
        Success,

        /// <summary>
        /// Access contention deferred the request.
        /// </summary>
        Skipped,
    }
}
