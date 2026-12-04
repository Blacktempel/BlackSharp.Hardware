// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads NVIDIA GPU memory temperature data from the underlying device or platform.
    /// </summary>
    internal sealed class NvidiaGpuMemoryTemperatureReader : IGPUSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGpuMemoryTemperatureReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="access">The access used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public NvidiaGpuMemoryTemperatureReader(GPUDeviceIdentity identity, INvidiaGpuMemoryTemperatureAccess access)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _access   = access   ?? throw new ArgumentNullException(nameof(access));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly INvidiaGpuMemoryTemperatureAccess _access;

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly GPUDeviceIdentity                 _identity;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            var result = _access.ReadMemoryTemperatures(_identity.PciAddress, out var values);

            if (result != NvidiaGpuTemperatureReadResult.Success)
            {
                snapshot.MemoryTemperatureSampleSkipped = result == NvidiaGpuTemperatureReadResult.Skipped;

                return snapshot;
            }

            // Preserve the physical ordering reported by the firmware because the topology word maps the entry index to
            // a memory group, chip and board side.
            for (int index = 0; index < values.SensorCount; ++index)
            {
                int temperature = values.GetTemperature(index);

                if (!GPUValueDecoder.IsTemperatureValid(temperature))
                {
                    continue;
                }

                GetSensorPosition(values.Topology, index, out int group, out int chip, out bool backSide);

                if (group < 0 || group >= 24)
                {
                    continue;
                }

                string position = ((char)('A' + group)).ToString()
                                + chip.ToString(CultureInfo.InvariantCulture);

                string sensorID = "NvidiaMemory"
                                + position
                                + (backSide ? "Back" : "Front");

                var name = new LocalizedSensorName(
                    backSide
                        ? SensorNameKey.GpuMemoryChipBackTemperature
                        : SensorNameKey.GpuMemoryChipTemperature,
                    position);

                snapshot.SetMemoryTemperatureSensor(sensorID, name, temperature);
            }

            return snapshot;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves sensor position.
        /// </summary>
        /// <param name="topology">The topology used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="group">When this method returns, contains the group result.</param>
        /// <param name="chip">When this method returns, contains the chip result.</param>
        /// <param name="backSide">When this method returns, contains the back side result.</param>
        internal static void GetSensorPosition(uint topology, int index, out int group, out int chip, out bool backSide)
        {
            // Bit 22 selects the four-entries-per-group layout used by boards that expose front and back sensors for
            // both memory chips. Older layouts expose two front-side chips per group.
            if ((topology & 0x00400000u) != 0)
            {
                group    = index >> 2;
                chip     = (index >> 1) & 1;
                backSide = (index & 1) != 0;

                return;
            }

            group    = index >> 1;
            chip     = index & 1;
            backSide = false;
        }

        #endregion
    }
}
