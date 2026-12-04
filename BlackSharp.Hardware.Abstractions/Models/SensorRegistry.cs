// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Models
{
    /// <summary>
    /// Keeps an ordered sensor collection and a keyed lookup synchronized.
    /// </summary>
    /// <typeparam name="TSensor">The sensor type.</typeparam>
    public sealed class SensorRegistry<TSensor>
        where TSensor : class, ISensor
    {
        #region Constructor

        /// <summary>
        /// Initializes a registry with ordinal key comparison.
        /// </summary>
        public SensorRegistry()
            : this(StringComparer.Ordinal)
        {
        }

        /// <summary>
        /// Initializes a registry with the specified key comparer.
        /// </summary>
        /// <param name="comparer">The local sensor identifier comparer.</param>
        public SensorRegistry(IEqualityComparer<string> comparer)
        {
            _sensorsByID = new Dictionary<string, TSensor>(comparer ?? throw new ArgumentNullException(nameof(comparer)));
        }

        #endregion

        #region Fields

        private readonly List<TSensor>               _sensors = new();

        /// <summary>
        /// Stores the known sensors by ID entries used by this component.
        /// </summary>
        private readonly Dictionary<string, TSensor> _sensorsByID;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the registered sensors in insertion order.
        /// </summary>
        public IReadOnlyList<TSensor> Sensors => _sensors;

        /// <summary>
        /// Gets a sensor by its local identifier.
        /// </summary>
        /// <param name="localID">The local sensor identifier.</param>
        /// <returns>The registered sensor.</returns>
        public TSensor this[string localID] => _sensorsByID[localID];

        #endregion

        #region Public

        /// <summary>
        /// Registers a sensor under its local identifier.
        /// </summary>
        /// <param name="localID">The local sensor identifier.</param>
        /// <param name="sensor">The sensor to register.</param>
        /// <returns>The registered sensor.</returns>
        public TSensor Add(string localID, TSensor sensor)
        {
            if (localID == null)
            {
                throw new ArgumentNullException(nameof(localID));
            }

            if (sensor == null)
            {
                throw new ArgumentNullException(nameof(sensor));
            }

            _sensorsByID.Add(localID, sensor);
            _sensors.Add(sensor);

            return sensor;
        }

        /// <summary>
        /// Determines whether a sensor is registered under the local identifier.
        /// </summary>
        /// <param name="localID">The local sensor identifier.</param>
        /// <returns><see langword="true"/> when a sensor is registered; otherwise, <see langword="false"/>.</returns>
        public bool Contains(string localID)
        {
            return _sensorsByID.ContainsKey(localID);
        }

        /// <summary>
        /// Applies an action to every registered sensor.
        /// </summary>
        /// <param name="action">The action to apply.</param>
        public void ForEach(Action<TSensor> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            foreach (var sensor in _sensors)
            {
                action(sensor);
            }
        }

        /// <summary>
        /// Tries to get a sensor by its local identifier.
        /// </summary>
        /// <param name="localID">The local sensor identifier.</param>
        /// <param name="sensor">The registered sensor when found.</param>
        /// <returns><see langword="true"/> when a sensor was found; otherwise, <see langword="false"/>.</returns>
        public bool TryGet(string localID, out TSensor sensor)
        {
            return _sensorsByID.TryGetValue(localID, out sensor);
        }

        #endregion
    }
}
