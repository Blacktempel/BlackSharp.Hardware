// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol
{
    /// <summary>
    /// Provides the nuc 126 sensor snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class Nuc126SensorSnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126SensorSnapshot"/> class.
        /// </summary>
        public Nuc126SensorSnapshot()
            : this(null, null, null, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126SensorSnapshot"/> class.
        /// </summary>
        /// <param name="voltages">The voltages used by the operation.</param>
        /// <param name="temperatures">The temperatures used by the operation.</param>
        /// <param name="fanSpeeds">The fan speeds used by the operation.</param>
        /// <param name="waterFlow">The water flow used by the operation.</param>
        public Nuc126SensorSnapshot(
            IReadOnlyList<double?> voltages,
            IReadOnlyList<double?> temperatures,
            IReadOnlyList<double?> fanSpeeds,
            double? waterFlow)
        {
            _voltages     = CopyValues(voltages    , VoltageCount    );
            _temperatures = CopyValues(temperatures, TemperatureCount);
            _fanSpeeds    = CopyValues(fanSpeeds   , FanCount        );
            WaterFlow     = waterFlow;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of voltage count.
        /// </summary>
        public const int VoltageCount     = 17;

        /// <summary>
        /// Defines the expected size of temperature count.
        /// </summary>
        public const int TemperatureCount = 9;

        /// <summary>
        /// Defines the expected size of fan count.
        /// </summary>
        public const int FanCount         = 7;

        private readonly double?[] _voltages;
        private readonly double?[] _temperatures;
        private readonly double?[] _fanSpeeds;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the voltages associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> Voltages => _voltages;

        /// <summary>
        /// Gets the temperatures associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> Temperatures => _temperatures;

        /// <summary>
        /// Gets the fan speeds associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> FanSpeeds => _fanSpeeds;

        /// <summary>
        /// Gets or sets the water flow.
        /// </summary>
        public double? WaterFlow { get; internal set; }

        #endregion

        #region Public

        /// <summary>
        /// Retrieves value.
        /// </summary>
        /// <param name="definition">The definition used by the operation.</param>
        /// <returns>The requested value.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="definition"/> is <see langword="null"/>.
        /// </exception>
        public double? GetValue(Nuc126SensorDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return definition.Source switch
            {
                Nuc126SensorSource.Voltage     => GetValue(_voltages, definition.Index),
                Nuc126SensorSource.Temperature => GetValue(_temperatures, definition.Index),
                Nuc126SensorSource.Fan         => GetValue(_fanSpeeds, definition.Index),
                Nuc126SensorSource.WaterFlow   => WaterFlow,
                _                              => null,
            };
        }

        #endregion

        #region Internal

        /// <summary>
        /// Updates fan speed.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">The value to use for set fan speed.</param>
        internal void SetFanSpeed(int index, double? value)
        {
            SetValue(_fanSpeeds, index, value);
        }

        /// <summary>
        /// Updates temperature.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">The value to use for set temperature.</param>
        internal void SetTemperature(int index, double? value)
        {
            SetValue(_temperatures, index, value);
        }

        /// <summary>
        /// Updates voltage.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">The value to use for set voltage.</param>
        internal void SetVoltage(int index, double? value)
        {
            SetValue(_voltages, index, value);
        }

        #endregion

        #region Private

        /// <summary>
        /// Copies values.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The copy values entries.</returns>
        private static double?[] CopyValues(IReadOnlyList<double?> source, int length)
        {
            var result = new double?[length];

            if (source == null)
            {
                return result;
            }

            for (int index = 0; index < source.Count && index < result.Length; ++index)
            {
                result[index] = source[index];
            }

            return result;
        }

        /// <summary>
        /// Retrieves value.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested value.</returns>
        private static double? GetValue(IReadOnlyList<double?> values, int index)
        {
            return index >= 0 && index < values.Count ? values[index] : null;
        }

        /// <summary>
        /// Updates value.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">The value to use for set value.</param>
        private static void SetValue(double?[] values, int index, double? value)
        {
            if (index >= 0 && index < values.Length)
            {
                values[index] = value;
            }
        }

        #endregion
    }
}
