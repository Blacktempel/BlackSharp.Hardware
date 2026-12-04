// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Defines the supported memory PMIC voltage refresh mode values.
    /// </summary>
    public enum MemoryPMICVoltageRefreshMode
    {
        /// <summary>
        /// Identifies the round robin memory PMIC voltage refresh mode option.
        /// </summary>
        RoundRobin  = 0,

        /// <summary>
        /// Identifies the all channels memory PMIC voltage refresh mode option.
        /// </summary>
        AllChannels = 1,
    }
}
