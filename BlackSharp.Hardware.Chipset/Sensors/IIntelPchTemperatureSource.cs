// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Chipset.Sensors
{
    /// <summary>
    /// Supplies the decoded temperature of the Intel platform controller hub.
    /// </summary>
    internal interface IIntelPchTemperatureSource
    {
        #region Public

        /// <summary>
        /// Reads the current PCH temperature.
        /// </summary>
        /// <returns>The temperature in degrees Celsius, or <see langword="null"/> if it is unavailable.</returns>
        double? ReadTemperature();

        #endregion
    }
}
