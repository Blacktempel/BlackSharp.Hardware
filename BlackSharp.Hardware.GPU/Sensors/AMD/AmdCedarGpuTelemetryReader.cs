// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.AMD
{
    /// <summary>
    /// Reads temperatures, clocks and PWM on supported AMD Cedar graphics adapters.
    /// </summary>
    internal sealed class AmdCedarGpuTelemetryReader : IGPUSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a reader for the specified AMD GPU.
        /// </summary>
        /// <param name="address">The PCI address of the GPU.</param>
        /// <param name="access">The source of the Cedar register readings.</param>
        /// <exception cref="ArgumentNullException">Thrown when either argument is <see langword="null"/>.</exception>
        public AmdCedarGpuTelemetryReader(GPUPciAddress address, IAmdCedarGpuTelemetryAccess access)
        {
            _address = address ?? throw new ArgumentNullException(nameof(address));
            _access  = access  ?? throw new ArgumentNullException(nameof(access ));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the Cedar adapter with the supported telemetry register layout.
        /// </summary>
        internal const ushort CedarRadeonDeviceID = 0x68F9;

        /// <summary>
        /// Supplies the Cedar register readings.
        /// </summary>
        private readonly IAmdCedarGpuTelemetryAccess _access;

        /// <summary>
        /// Identifies the GPU whose registers are read.
        /// </summary>
        private readonly GPUPciAddress               _address;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            _access.ReadTelemetry(_address, snapshot);

            return snapshot;
        }

        #endregion
    }
}
