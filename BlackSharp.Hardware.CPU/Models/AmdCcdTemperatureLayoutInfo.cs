// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the AMD ccd temperature layout info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class AmdCcdTemperatureLayoutInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdCcdTemperatureLayoutInfo"/> class.
        /// </summary>
        /// <param name="registerOffset">The register offset used by the operation.</param>
        /// <param name="sensorCount">The sensor count used by the operation.</param>
        internal AmdCcdTemperatureLayoutInfo(uint registerOffset, int sensorCount)
        {
            RegisterOffset = registerOffset;
            SensorCount    = sensorCount;
            RegisterStride = sizeof(uint);
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the register offset.
        /// </summary>
        public uint RegisterOffset { get; }

        /// <summary>
        /// Gets the sensor count.
        /// </summary>
        public int SensorCount { get; }

        /// <summary>
        /// Gets the register stride.
        /// </summary>
        public int RegisterStride { get; }

        #endregion
    }
}
