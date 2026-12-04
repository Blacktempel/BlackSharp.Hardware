// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.AMD
{
    /// <summary>
    /// Defines the contract for AMD GPU memory temperature access operations.
    /// </summary>
    internal interface IAmdGpuMemoryTemperatureAccess
    {
        #region Public

        /// <summary>
        /// Attempts to read memory temperatures.
        /// </summary>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="values">When this method returns, contains the values result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadMemoryTemperatures(GPUPciAddress pciAddress, out AmdGpuMemoryTemperatureValues values);

        #endregion
    }
}
