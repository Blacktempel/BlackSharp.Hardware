// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.GPU.Sensors.AMD
{
    /// <summary>
    /// Reads AMD GPU memory temperature data from the underlying device or platform.
    /// </summary>
    internal sealed class AmdGpuMemoryTemperatureReader :
        IGPUSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdGpuMemoryTemperatureReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="access">The access used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public AmdGpuMemoryTemperatureReader(GPUDeviceIdentity identity, IAmdGpuMemoryTemperatureAccess access)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _access   = access   ?? throw new ArgumentNullException(nameof(access));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed family 7 positions value used by this component.
        /// </summary>
        private const string Family7Positions = "ABCDEFGHIJKL";

        /// <summary>
        /// Defines the fixed family 8 positions value used by this component.
        /// </summary>
        private const string Family8Positions = "CDBAEFHG";

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IAmdGpuMemoryTemperatureAccess _access;

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly GPUDeviceIdentity              _identity;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            if (!_access.TryReadMemoryTemperatures(_identity.PciAddress, out var values))
            {
                return snapshot;
            }

            // The diagnostic table contains one raw IEEE-754 value per physical memory sensor. Invalid and unused slots
            // remain in the table and must not become visible sensors.
            for (int index = 0; index < values.SensorCount; ++index)
            {
                var temperature = DecodeTemperature(values.GetTemperatureRawValue(index));

                if (!temperature.HasValue)
                {
                    continue;
                }

                snapshot.SetMemoryTemperatureSensor(
                    "AmdMemory"
                  + values.Family.ToString(CultureInfo.InvariantCulture)
                  + "Sensor"
                  + index.ToString(CultureInfo.InvariantCulture),
                    GetSensorName(values.Family, index),
                    temperature);
            }

            return snapshot;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes decode temperature for the AMD GPU memory temperature component.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The value produced by decode temperature.</returns>
        internal static double? DecodeTemperature(uint rawValue)
        {
            // The firmware returns the temperature as the bit pattern of a single-precision float, not as an integer
            // temperature with a scale factor.
            double temperature = BitConverter.ToSingle(BitConverter.GetBytes(rawValue), 0);

            return temperature != 0
                && GPUValueDecoder.IsTemperatureValid(temperature)
                 ? temperature
                 : (double?)null;
        }

        /// <summary>
        /// Retrieves sensor name.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested sensor name.</returns>
        internal static LocalizedSensorName GetSensorName(uint family, int index)
        {
            string positions;

            if (family == 7)
            {
                positions = Family7Positions;
            }
            else if (family == 8)
            {
                positions = Family8Positions;
            }
            else
            {
                positions = null;
            }

            if (positions == null
             || index < 0
             || index / 2 >= positions.Length)
            {
                return new LocalizedSensorName(SensorNameKey.GpuMemoryTemperatureNumber, index);
            }

            int firstDie = 2 * (index & 1);

            // Each letter identifies a memory position and adjacent table entries cover die pairs 0/1 and 2/3.
            string position = positions[index / 2]
                            + firstDie.ToString(CultureInfo.InvariantCulture)
                            + "/"
                            + (firstDie + 1).ToString(CultureInfo.InvariantCulture);

            return new LocalizedSensorName(SensorNameKey.GpuMemoryChipTemperature, position);
        }

        #endregion
    }
}
