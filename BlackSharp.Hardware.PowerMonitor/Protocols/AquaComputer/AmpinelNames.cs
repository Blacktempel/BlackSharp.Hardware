// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    using BlackSharp.Hardware.Localization;

    /// <summary>
    /// Provides the AMPINEL names implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AmpinelNames
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmpinelNames"/> class.
        /// </summary>
        /// <param name="sensorNames">The sensor names used by the operation.</param>
        /// <param name="additionalNames">The additional names used by the operation.</param>
        public AmpinelNames(IReadOnlyList<string> sensorNames, IReadOnlyList<string> additionalNames)
        {
            SensorNames     = sensorNames     ?? Array.Empty<string>();
            AdditionalNames = additionalNames ?? Array.Empty<string>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the default sensor names used when no explicit value is supplied.
        /// </summary>
        private static readonly LocalizedSensorName[] s_defaultSensorNames =
        {
            SensorNameKey.Power,
            SensorNameKey.Current,
            SensorNameKey.CurrentDeviation,
            SensorNameKey.TemperatureIn,
            SensorNameKey.TemperatureOut,
            SensorNameKey.HotspotTemperature,
            SensorNameKey.TemperatureSensor1,
            SensorNameKey.Vcc,
            new LocalizedSensorName(SensorNameKey.SensorNumber, 1),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 2),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 3),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 4),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 5),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 6),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 7),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 8),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 9),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 10),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 11),
            new LocalizedSensorName(SensorNameKey.SensorNumber, 12),
        };

        /// <summary>
        /// Stores the invariant names written by the AMPINEL firmware for an unchanged profile.
        /// </summary>
        private static readonly string[] s_defaultProtocolSensorNames =
        {
            "Power",
            "Current",
            "Deviation",
            "Temp. In",
            "Temp. Out",
            "Hotspot",
            "Temp. T1",
            "VCC In",
            "Sensor 1",
            "Sensor 2",
            "Sensor 3",
            "Sensor 4",
            "Sensor 5",
            "Sensor 6",
            "Sensor 7",
            "Sensor 8",
            "Sensor 9",
            "Sensor 10",
            "Sensor 11",
            "Sensor 12",
        };

        #endregion

        #region Properties

        /// <summary>
        /// Gets the default.
        /// </summary>
        public static AmpinelNames Default { get; } = new AmpinelNames(Array.Empty<string>(), Array.Empty<string>());

        /// <summary>
        /// Gets the sensor names associated with this instance.
        /// </summary>
        public IReadOnlyList<string> SensorNames { get; }

        /// <summary>
        /// Gets the additional names associated with this instance.
        /// </summary>
        public IReadOnlyList<string> AdditionalNames { get; }

        #endregion

        #region Public

        /// <summary>
        /// Retrieves sensor name.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested sensor name.</returns>
        public LocalizedSensorName GetSensorName(int index)
        {
            if (index >= 0 && index < SensorNames.Count && !string.IsNullOrWhiteSpace(SensorNames[index]))
            {
                // Preserve localization when the device still reports the protocol's factory-default name.
                if (index < s_defaultProtocolSensorNames.Length
                 && string.Equals(SensorNames[index], s_defaultProtocolSensorNames[index], StringComparison.Ordinal))
                {
                    return s_defaultSensorNames[index];
                }

                return LocalizedSensorName.FromDefaultText(SensorNames[index]);
            }

            return index >= 0 && index < s_defaultSensorNames.Length
                 ? s_defaultSensorNames[index]
                 : new LocalizedSensorName(SensorNameKey.SensorNumber, index + 1);
        }

        #endregion
    }
}
