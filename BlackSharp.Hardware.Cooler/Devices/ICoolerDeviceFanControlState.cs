// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Models;

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Captures and restores a cooler's native fan configuration when the common fan modes cannot represent it.
    /// </summary>
    internal interface ICoolerDeviceFanControlState
    {
        #region Public

        /// <summary>
        /// Captures the original device configuration before the first control write.
        /// </summary>
        /// <param name="control">The control whose configuration will be changed.</param>
        /// <returns><see langword="true"/> when the configuration can later be restored.</returns>
        bool TryCaptureFanControlState(CoolerFanControlChannel control);

        /// <summary>
        /// Restores the captured native configurations for all changed controls.
        /// </summary>
        /// <returns><see langword="true"/> when every captured configuration was restored.</returns>
        bool TryRestoreFanControlState();

        #endregion
    }
}
