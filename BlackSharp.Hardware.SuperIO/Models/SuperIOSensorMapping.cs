// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.Models
{
    /// <summary>
    /// Provides the super I/O sensor mapping implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SuperIOSensorMapping
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SuperIOSensorMapping"/> class.
        /// </summary>
        /// <param name="sensorID">The sensor ID used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="multiplier">The multiplier used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="isHidden">The is hidden used by the operation.</param>
        public SuperIOSensorMapping(
            string sensorID,
            string name = "",
            double multiplier = 1.0,
            double offset = 0.0,
            string unit = "",
            bool isHidden = false)
        {
            SensorID   = sensorID ?? string.Empty;
            Name       = name     ?? string.Empty;
            Multiplier = multiplier;
            Offset     = offset;
            Unit       = unit ?? string.Empty;
            IsHidden   = isHidden;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the sensor ID.
        /// </summary>
        public string SensorID { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the multiplier.
        /// </summary>
        public double Multiplier { get; }

        /// <summary>
        /// Gets the offset.
        /// </summary>
        public double Offset { get; }

        /// <summary>
        /// Gets the unit.
        /// </summary>
        public string Unit { get; }

        /// <summary>
        /// Gets a value indicating whether the hidden condition is present.
        /// </summary>
        public bool IsHidden { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes apply for the super I/O sensor mapping component.
        /// </summary>
        /// <param name="reading">The reading used by the operation.</param>
        public void Apply(MainboardSensorReading reading)
        {
            if (!string.IsNullOrWhiteSpace(Name))
            {
                reading.Name = Name;
            }

            if (reading.Value.HasValue)
            {
                reading.Value = reading.Value.Value * Multiplier + Offset;
            }

            if (!string.IsNullOrWhiteSpace(Unit))
            {
                reading.Unit = Unit;
            }
        }

        #endregion
    }
}
