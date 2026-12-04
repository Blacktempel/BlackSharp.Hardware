// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads NVIDIA GPU thermal register data from the underlying device or platform.
    /// </summary>
    internal sealed class NvidiaGpuThermalRegisterReader :
        IGPUSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGpuThermalRegisterReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="access">The access used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public NvidiaGpuThermalRegisterReader(GPUDeviceIdentity identity, INvidiaGpuThermalRegisterAccess access)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _access   = access   ?? throw new ArgumentNullException(nameof(access  ));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly INvidiaGpuThermalRegisterAccess _access;

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly GPUDeviceIdentity               _identity;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            var result = _access.ReadThermalRegisters(_identity.PciAddress, out var values);

            if (result != NvidiaGpuTemperatureReadResult.Success)
            {
                snapshot.HotSpotTemperatureSampleSkipped = result == NvidiaGpuTemperatureReadResult.Skipped;

                return snapshot;
            }

            for (int i = 0; i < values.HotSpotRawValueCount; ++i)
            {
                snapshot.SetHotSpotTemperatureSensor(i, DecodeRegisterTemperature(values.GetHotSpotRawValue(i)));
            }

            return snapshot;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes decode register temperature for the NVIDIA GPU thermal register component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode register temperature.</returns>
        internal static double? DecodeRegisterTemperature(uint raw)
        {
            if ((raw & 0x40000000u) == 0)
            {
                return null;
            }

            return (raw & 0xFFFFu) / 256.0;
        }

        #endregion
    }
}
