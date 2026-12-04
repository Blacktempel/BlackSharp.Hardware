// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA cooler policy values.
    /// </summary>
    internal enum NvidiaCoolerPolicy
    {
        /// <summary>
        /// Indicates that no NVIDIA cooler policy option is selected.
        /// </summary>
        None                  = 0,

        /// <summary>
        /// Identifies the manual NVIDIA cooler policy option.
        /// </summary>
        Manual                = 1,

        /// <summary>
        /// Identifies the performance NVIDIA cooler policy option.
        /// </summary>
        Performance           = 2,

        /// <summary>
        /// Identifies the temperature discrete NVIDIA cooler policy option.
        /// </summary>
        TemperatureDiscrete   = 4,

        /// <summary>
        /// Identifies the temperature continuous NVIDIA cooler policy option.
        /// </summary>
        TemperatureContinuous = 8,

        /// <summary>
        /// Identifies the silent NVIDIA cooler policy option.
        /// </summary>
        Silent                = 16,

        /// <summary>
        /// Identifies the auto NVIDIA cooler policy option.
        /// </summary>
        Auto                  = 32,
    }
}
