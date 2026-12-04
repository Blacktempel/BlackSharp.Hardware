// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Defines the contract for GPU sensor operations.
    /// </summary>
    public interface IGPUSensorReader
    {
        #region Public

        /// <summary>
        /// Processes read for the GPU sensor component.
        /// </summary>
        /// <param name="physicalAdapterIndex">The physical adapter index used by the operation.</param>
        /// <returns>The value produced by read.</returns>
        GPULiveSensorSnapshot Read(int physicalAdapterIndex);

        #endregion
    }
}
