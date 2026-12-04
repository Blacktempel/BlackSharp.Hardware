// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Models.Nvidia;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Defines the contract for NVIDIA GPU memory temperature access operations.
    /// </summary>
    internal interface INvidiaGpuMemoryTemperatureAccess
    {
        #region Public

        /// <summary>
        /// Attempts to read memory temperatures.
        /// </summary>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="values">When this method returns, contains the values result.</param>
        /// <returns>The status of the temperature read.</returns>
        NvidiaGpuTemperatureReadResult ReadMemoryTemperatures(GPUPciAddress pciAddress, out NvidiaGpuMemoryTemperatureValues values);

        #endregion
    }
}
