// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Defines the contract for GPU device operations.
    /// </summary>
    public interface IGPUDeviceEnumerator
    {
        #region Public

        /// <summary>
        /// Retrieves display adapters.
        /// </summary>
        /// <returns>The requested display adapters entries.</returns>
        IReadOnlyList<GPUDeviceIdentity> GetDisplayAdapters();

        #endregion
    }
}
