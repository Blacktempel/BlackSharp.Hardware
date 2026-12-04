// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Exposes read-only ChromeOS EC memory-map and sensor-name queries.
    /// </summary>
    internal interface IChromeOsEcAccess
    {
        /// <summary>
        /// Attempts to read the 32-byte temperature and fan memory map.
        /// </summary>
        /// <param name="data">Receives the memory-map data.</param>
        /// <returns><see langword="true"/> when a compatible EC responds.</returns>
        bool TryReadSensorMemoryMap(out byte[] data);

        /// <summary>
        /// Attempts to read one firmware-provided temperature-sensor name.
        /// </summary>
        /// <param name="index">The temperature-sensor index.</param>
        /// <param name="name">Receives the sensor name.</param>
        /// <returns><see langword="true"/> when the name was returned.</returns>
        bool TryReadTemperatureSensorName(uint index, out string name);
    }
}
