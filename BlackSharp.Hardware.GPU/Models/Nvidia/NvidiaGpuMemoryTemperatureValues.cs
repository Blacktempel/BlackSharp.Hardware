// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models.Nvidia
{
    /// <summary>
    /// Provides the NVIDIA GPU memory temperature values implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class NvidiaGpuMemoryTemperatureValues
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGpuMemoryTemperatureValues"/> class.
        /// </summary>
        /// <param name="topology">The topology used by the operation.</param>
        /// <param name="sensorCount">The sensor count used by the operation.</param>
        /// <param name="temperatures">The temperatures used by the operation.</param>
        public NvidiaGpuMemoryTemperatureValues(uint topology, int sensorCount, IReadOnlyList<int> temperatures)
        {
            Topology      = topology;
            _temperatures = temperatures?.Take(sensorCount).ToArray() ?? Array.Empty<int>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known temperatures entries used by this component.
        /// </summary>
        private readonly int[] _temperatures;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the sensor count.
        /// </summary>
        public int SensorCount => _temperatures.Length;

        /// <summary>
        /// Gets the topology.
        /// </summary>
        public uint Topology { get; }

        #endregion

        #region Public

        /// <summary>
        /// Retrieves temperature.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested temperature.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is outside the supported range.
        /// </exception>
        public int GetTemperature(int index)
        {
            if (index < 0 || index >= _temperatures.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _temperatures[index];
        }

        #endregion
    }
}
