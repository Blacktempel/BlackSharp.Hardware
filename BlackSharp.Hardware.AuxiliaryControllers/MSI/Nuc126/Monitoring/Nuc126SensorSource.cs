// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring
{
    /// <summary>
    /// Defines the supported nuc 126 sensor source values.
    /// </summary>
    public enum Nuc126SensorSource
    {
        /// <summary>
        /// Identifies the voltage nuc 126 sensor source option.
        /// </summary>
        Voltage     = 0,

        /// <summary>
        /// Identifies the temperature nuc 126 sensor source option.
        /// </summary>
        Temperature = 1,

        /// <summary>
        /// Identifies the fan nuc 126 sensor source option.
        /// </summary>
        Fan         = 2,

        /// <summary>
        /// Identifies the water flow nuc 126 sensor source option.
        /// </summary>
        WaterFlow   = 3,
    }
}
