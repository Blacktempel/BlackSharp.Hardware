// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Globalization;

namespace BlackSharp.Hardware.GPU.Hardware
{
    /// <summary>
    /// Maintains sensors for the reported voltage, current and power of each GPU rail channel.
    /// </summary>
    internal sealed class GPUPowerRailSensors
    {
        #region Constructor

        /// <summary>
        /// Initializes the rail sensors for a GPU.
        /// </summary>
        /// <param name="hardwareID">The GPU's hardware identifier.</param>
        internal GPUPowerRailSensors(string hardwareID)
        {
            _hardwareID = hardwareID;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Holds the GPU's hardware identifier.
        /// </summary>
        private readonly string _hardwareID;

        /// <summary>
        /// Holds the sensors ordered by channel index, rail identifier and measurement type.
        /// </summary>
        private readonly SortedDictionary<RailSensorKey, GPUSensor> _sensors = new();

        #endregion

        #region Internal

        /// <summary>
        /// Clears previous readings and assigns the available values from each rail sample.
        /// </summary>
        /// <param name="samples">The current rail samples.</param>
        internal void Apply(IList<GPUPowerRailSnapshot> samples)
        {
            // Reset the readings of all registered rail sensors.
            foreach (var sensor in _sensors.Values)
            {
                sensor.Value = null;
            }

            // Publish each available quantity under its channel and rail identifier.
            foreach (var sample in samples)
            {
                SetValue(sample, SensorType.Power  , HardwareUnits.Watts  , sample.Power  );
                SetValue(sample, SensorType.Current, HardwareUnits.Amperes, sample.Current);
                SetValue(sample, SensorType.Voltage, HardwareUnits.Volts  , sample.Voltage);
            }
        }

        /// <summary>
        /// Adds the registered rail sensors in channel order.
        /// </summary>
        /// <param name="candidates">The collection that receives the rail sensors.</param>
        internal void AddTo(ICollection<ISensor> candidates)
        {
            // Add each rail sensor to the hardware's lifecycle candidates.
            foreach (var sensor in _sensors.Values)
            {
                candidates.Add(sensor);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Sets a valid reading on the sensor for the specified rail and quantity.
        /// </summary>
        /// <param name="sample">The electrical rail sample.</param>
        /// <param name="type">The quantity's sensor type.</param>
        /// <param name="unit">The quantity's unit.</param>
        /// <param name="value">The reading in the specified unit, or null when unavailable.</param>
        private void SetValue(GPUPowerRailSnapshot sample, SensorType type, string unit, double? value)
        {
            if (!value.HasValue || value.Value < 0 || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            {
                return;
            }

            var key = new RailSensorKey(sample.ChannelIndex, sample.RailID, type);

            if (!_sensors.TryGetValue(key, out var sensor))
            {
                var sensorID = "PowerRail" + sample.RailID.ToString("X2", CultureInfo.InvariantCulture)
                             + "Channel" + sample.ChannelIndex.ToString(CultureInfo.InvariantCulture)
                             + type;

                var name = NvidiaGpuPowerRailSensorName.GetName(
                    sample.RailID, sample.ChannelIndex, sample.HasDuplicateRailID, sample.IsSummation, sample.IsEstimated, type);

                sensor = new GPUSensor(HardwareIDUtilities.CombineSegments(_hardwareID, HardwareIDSegments.Sensor, sensorID), name, type, unit);
                _sensors.Add(key, sensor);
            }

            sensor.Value = value.Value;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies one quantity from a native rail channel.
        /// </summary>
        private readonly struct RailSensorKey : IComparable<RailSensorKey>
        {
            #region Constructor

            /// <summary>
            /// Initializes the key with the channel index, rail ID and sensor type.
            /// </summary>
            /// <param name="channelIndex">The native channel index.</param>
            /// <param name="railID">The native rail identifier.</param>
            /// <param name="type">The measurement's sensor type.</param>
            internal RailSensorKey(int channelIndex, int railID, SensorType type)
            {
                _channelIndex = channelIndex;
                _railID       = railID;
                _type         = type;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Holds the native channel index.
            /// </summary>
            private readonly int _channelIndex;

            /// <summary>
            /// Holds the native rail identifier.
            /// </summary>
            private readonly int _railID;

            /// <summary>
            /// Holds the measurement's sensor type.
            /// </summary>
            private readonly SensorType _type;

            #endregion

            #region Public

            /// <summary>
            /// Compares the channel index, then rail identifier and then sensor type.
            /// </summary>
            /// <param name="other">The key to compare against.</param>
            /// <returns>A negative value, zero, or a positive value according to the sort order.</returns>
            public int CompareTo(RailSensorKey other)
            {
                var result = _channelIndex.CompareTo(other._channelIndex);

                if (result != 0)
                {
                    return result;
                }

                result = _railID.CompareTo(other._railID);

                return result != 0 ? result : ((int)_type).CompareTo((int)other._type);
            }

            #endregion
        }

        #endregion
    }
}
