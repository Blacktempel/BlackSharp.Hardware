// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;

namespace BlackSharp.Hardware.GPU.Tests.Sensors
{
    /// <summary>
    /// Creates deterministic readers tagged with the selected telemetry source.
    /// </summary>
    internal sealed class TestGPUPlatformReaderFactory : IGPUPlatformReaderFactory
    {
        #region Public

        /// <inheritdoc/>
        public IGPUSensorReader Create(GPUPlatformReaderKind kind, GPUDeviceIdentity identity, INvidiaGpuI2CAccess nvidiaI2CAccess)
        {
            return new Reader(kind);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies a selected source through an empty synthetic reading.
        /// </summary>
        internal sealed class Reader : IGPUSensorReader
        {
            #region Constructor

            /// <summary>
            /// Creates a reader tagged with a telemetry source.
            /// </summary>
            /// <param name="kind">The source selected by the factory.</param>
            internal Reader(GPUPlatformReaderKind kind)
            {
                Kind = kind;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the telemetry source selected for the reader.
            /// </summary>
            internal GPUPlatformReaderKind Kind { get; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public GPULiveSensorSnapshot Read(int gpuIndex)
            {
                return new GPULiveSensorSnapshot();
            }

            #endregion
        }

        #endregion
    }
}
