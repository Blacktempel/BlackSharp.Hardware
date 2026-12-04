// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Provides the AMD GPU memory temperature values implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AmdGpuMemoryTemperatureValues
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdGpuMemoryTemperatureValues"/> class.
        /// </summary>
        /// <param name="tableVersion">The table version used by the operation.</param>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="sensorCount">The sensor count used by the operation.</param>
        /// <param name="temperatureRawValues">The temperature raw values used by the operation.</param>
        public AmdGpuMemoryTemperatureValues(
            uint tableVersion,
            uint family,
            int sensorCount,
            IReadOnlyList<uint> temperatureRawValues)
        {
            TableVersion          = tableVersion;
            Family                = family;
            _temperatureRawValues = temperatureRawValues?.Take(sensorCount).ToArray() ?? Array.Empty<uint>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known temperature raw values entries used by this component.
        /// </summary>
        private readonly uint[] _temperatureRawValues;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the family.
        /// </summary>
        public uint Family { get; }

        /// <summary>
        /// Gets the sensor count.
        /// </summary>
        public int SensorCount => _temperatureRawValues.Length;

        /// <summary>
        /// Gets the table version.
        /// </summary>
        public uint TableVersion { get; }

        #endregion

        #region Public

        /// <summary>
        /// Retrieves temperature raw value.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested temperature raw value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is outside the supported range.
        /// </exception>
        public uint GetTemperatureRawValue(int index)
        {
            if (index < 0 || index >= _temperatureRawValues.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _temperatureRawValues[index];
        }

        #endregion
    }
}
