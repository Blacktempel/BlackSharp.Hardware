// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.AMD
{
    /// <summary>
    /// Supplies readings from the AMD Cedar GPU registers.
    /// </summary>
    internal interface IAmdCedarGpuTelemetryAccess
    {
        /// <summary>
        /// Adds available temperatures, clocks and PWM to a snapshot.
        /// </summary>
        /// <param name="pciAddress">The PCI address of the GPU.</param>
        /// <param name="snapshot">The GPU snapshot that receives the available readings.</param>
        void ReadTelemetry(GPUPciAddress pciAddress, GPULiveSensorSnapshot snapshot);
    }
}
