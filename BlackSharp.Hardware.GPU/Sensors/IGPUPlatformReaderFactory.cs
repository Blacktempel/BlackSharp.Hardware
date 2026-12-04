// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Creates readers for selected platform telemetry sources.
    /// </summary>
    internal interface IGPUPlatformReaderFactory
    {
        /// <summary>
        /// Creates a reader for the requested source.
        /// </summary>
        /// <param name="kind">The platform telemetry source.</param>
        /// <param name="identity">The adapter to read.</param>
        /// <param name="nvidiaI2CAccess">The optional I2C access for the NVAPI reader.</param>
        /// <returns>The reader for the requested source.</returns>
        IGPUSensorReader Create(GPUPlatformReaderKind kind, GPUDeviceIdentity identity, INvidiaGpuI2CAccess nvidiaI2CAccess);
    }
}
