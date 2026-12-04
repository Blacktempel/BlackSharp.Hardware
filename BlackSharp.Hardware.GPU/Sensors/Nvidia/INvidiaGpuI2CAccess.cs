// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Defines the contract for NVIDIA GPU I2C access operations.
    /// </summary>
    internal interface INvidiaGpuI2CAccess
    {
        #region Public

        /// <summary>
        /// Attempts to read byte.
        /// </summary>
        /// <param name="pciAddress">The PCI address used by the operation.</param>
        /// <param name="route">The route used by the operation.</param>
        /// <param name="deviceAddress">The device address involved in the operation.</param>
        /// <param name="registerAddress">The register address used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadByte(GPUPciAddress pciAddress, byte route, byte deviceAddress, byte registerAddress, out byte value);

        #endregion
    }
}
