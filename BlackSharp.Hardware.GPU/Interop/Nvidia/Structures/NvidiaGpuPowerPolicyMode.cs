// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Describes one supported NVIDIA power-policy request layout.
    /// </summary>
    internal readonly struct NvidiaGpuPowerPolicyMode
    {
        #region Constructor

        /// <summary>
        /// Initializes a power-policy request layout.
        /// </summary>
        /// <param name="infoVersion">The information-request version.</param>
        /// <param name="infoSize">The minimum information-buffer size.</param>
        /// <param name="infoBase">The first information-record offset.</param>
        /// <param name="measurementVersion">The measurement-request version.</param>
        /// <param name="measurementSize">The minimum measurement-buffer size.</param>
        /// <param name="measurementBase">The first measurement-record offset.</param>
        public NvidiaGpuPowerPolicyMode(
            uint infoVersion,
            int infoSize,
            int infoBase,
            uint measurementVersion,
            int measurementSize,
            int measurementBase)
        {
            InfoVersion        = infoVersion;
            InfoSize           = infoSize;
            InfoBase           = infoBase;
            MeasurementVersion = measurementVersion;
            MeasurementSize    = measurementSize;
            MeasurementBase    = measurementBase;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the information-request version.
        /// </summary>
        public uint InfoVersion { get; }

        /// <summary>
        /// Gets the minimum information-buffer size.
        /// </summary>
        public int InfoSize { get; }

        /// <summary>
        /// Gets the first information-record offset.
        /// </summary>
        public int InfoBase { get; }

        /// <summary>
        /// Gets the measurement-request version.
        /// </summary>
        public uint MeasurementVersion { get; }

        /// <summary>
        /// Gets the minimum measurement-buffer size.
        /// </summary>
        public int MeasurementSize { get; }

        /// <summary>
        /// Gets the first measurement-record offset.
        /// </summary>
        public int MeasurementBase { get; }

        #endregion
    }
}
