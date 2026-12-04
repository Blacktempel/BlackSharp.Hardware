// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Battery.Devices
{
    /// <summary>
    /// Supplies discovered battery devices.
    /// </summary>
    internal interface IBatteryDeviceEnumerator
    {
        #region Public

        /// <summary>
        /// Enumerates battery devices.
        /// </summary>
        /// <returns>The battery devices found in this scan.</returns>
        IReadOnlyList<IBatteryDevice> GetDevices();

        #endregion
    }
}
