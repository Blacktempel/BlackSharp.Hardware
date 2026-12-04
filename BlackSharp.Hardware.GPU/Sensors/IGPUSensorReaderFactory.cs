// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Creates sensor readers for discovered GPU devices.
    /// </summary>
    public interface IGPUSensorReaderFactory
    {
        #region Public

        /// <summary>
        /// Creates the reader used to poll the specified GPU.
        /// </summary>
        /// <param name="identity">The discovered adapter.</param>
        /// <returns>The reader for that adapter.</returns>
        IGPUSensorReader Create(GPUDeviceIdentity identity);

        #endregion
    }
}
