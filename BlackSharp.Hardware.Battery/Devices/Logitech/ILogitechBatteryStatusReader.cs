// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Supplies battery percentages through supplementary Logitech transport protocols.
    /// </summary>
    internal interface ILogitechBatteryStatusReader
    {
        #region Public

        /// <summary>
        /// Reads the current percentage and its corresponding power state.
        /// </summary>
        /// <param name="chargeLevel">Receives the device-reported percentage.</param>
        /// <param name="powerState">Receives the charging, discharging and external-power flags.</param>
        /// <returns><see langword="true"/> when a matched, valid battery status was read.</returns>
        bool TryRead(out double? chargeLevel, out uint powerState);

        #endregion
    }
}
