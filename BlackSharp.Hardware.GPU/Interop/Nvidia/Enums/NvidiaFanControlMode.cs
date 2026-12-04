// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA fan control mode values.
    /// </summary>
    internal enum NvidiaFanControlMode : uint
    {
        /// <summary>
        /// Identifies the auto NVIDIA fan control mode option.
        /// </summary>
        Auto   = 0,

        /// <summary>
        /// Identifies the manual NVIDIA fan control mode option.
        /// </summary>
        Manual = 1,
    }
}
