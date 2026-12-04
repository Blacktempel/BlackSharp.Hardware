// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Allows a GPU reader to retry vendor-API state at the monitor's serialized rediscovery boundary.
    /// </summary>
    internal interface IGPUVendorApiRecovery
    {
        /// <summary>
        /// Prepares the reader for a hardware rediscovery pass.
        /// </summary>
        void PrepareForRediscovery();
    }
}
