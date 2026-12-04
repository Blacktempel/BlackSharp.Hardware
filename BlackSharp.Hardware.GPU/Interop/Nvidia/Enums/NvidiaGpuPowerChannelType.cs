// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Identifies the processing applied to a GPU power-monitor channel.
    /// </summary>
    internal enum NvidiaGpuPowerChannelType
    {
        /// <summary>
        /// Identifies the sum of other power-monitor channels.
        /// </summary>
        Summation = 1,

        /// <summary>
        /// Identifies a power estimate.
        /// </summary>
        Estimation = 2,

        /// <summary>
        /// Identifies a slow power channel.
        /// </summary>
        Slow = 3,

        /// <summary>
        /// Identifies a Gemini correction channel.
        /// </summary>
        GeminiCorrection = 4,

        /// <summary>
        /// Identifies the C1X power channel.
        /// </summary>
        C1X = 5,

        /// <summary>
        /// Identifies a power estimate based on a performance-state lookup table.
        /// </summary>
        PStateEstimation = 7,
    }
}
