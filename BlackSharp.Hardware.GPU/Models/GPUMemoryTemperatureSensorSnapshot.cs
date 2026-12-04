// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Provides the GPU memory temperature sensor snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUMemoryTemperatureSensorSnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUMemoryTemperatureSensorSnapshot"/> class.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="name"/> is <see langword="null"/>.
        /// </exception>
        public GPUMemoryTemperatureSensorSnapshot(string sensorID, LocalizedSensorName name, double? temperature)
        {
            ID          = sensorID ?? string.Empty;
            Name        = name     ?? throw new ArgumentNullException(nameof(name));
            Temperature = temperature;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the stable identifier associated with this instance.
        /// </summary>
        public string ID { get; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public LocalizedSensorName Name { get; internal set; }

        /// <summary>
        /// Gets or sets the temperature.
        /// </summary>
        public double? Temperature { get; set; }

        #endregion
    }
}
