// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop;

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Decodes HID++ battery percentages and power states.
    /// </summary>
    internal static class LogitechHidBatteryStatusDecoder
    {
        #region Internal

        /// <summary>
        /// Decodes the payload of a matched Battery Level Status eply.
        /// </summary>
        /// <param name="report">The complete HID++ report.</param>
        /// <param name="length">The number of received bytes.</param>
        /// <param name="chargeLevel">Receives the reported percentage, when known.</param>
        /// <param name="powerState">Receives the charging, discharging and external-power flags.</param>
        /// <returns><see langword="true"/> when the reply contains a valid battery status.</returns>
        internal static bool TryDecodeLevelStatus(byte[] report, int length, out double? chargeLevel, out uint powerState)
        {
            chargeLevel = null;
            powerState  = 0;

            if (report == null || length > report.Length || length < 7 || report[4] > 100 || report[6] > 7)
            {
                return false;
            }

            // This older feature uses zero for an unknown percentage, particularly while charging.
            if (report[4] > 0)
            {
                chargeLevel = report[4];
            }

            switch (report[6])
            {
                case 0:
                    powerState = BatteryNativeMethods.BatteryPowerDischarging;
                    break;
                case 1:
                case 2:
                case 4:
                    powerState = BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging;
                    break;
                case 3:
                    powerState  = BatteryNativeMethods.BatteryPowerOnLine;
                    chargeLevel = 100;
                    break;
            }

            return true;
        }

        /// <summary>
        /// Decodes a matched Unified Battery status reply using its advertised capabilities.
        /// </summary>
        /// <param name="report">The complete HID++ report.</param>
        /// <param name="length">The number of received bytes.</param>
        /// <param name="reportsPercentage">Whether GetCapabilities advertises state-of-charge reporting.</param>
        /// <param name="chargeLevel">Receives the device-reported percentage when available.</param>
        /// <param name="powerState">Receives the charging, discharging and critical-battery flags.</param>
        /// <returns><see langword="true"/> when the reply contains a valid battery status.</returns>
        internal static bool TryDecodeUnifiedBattery(byte[] report, int length, bool reportsPercentage, out double? chargeLevel, out uint powerState)
        {
            chargeLevel = null;
            powerState  = 0;

            if (report == null || length > report.Length || length < 8 || report[6] > 4
             || (reportsPercentage && report[4] > 100))
            {
                return false;
            }

            // Interpret coarse level bits as ordinal states; state-of-charge reports can contain zero percent.
            if (reportsPercentage)
            {
                chargeLevel = report[4];
            }

            switch (report[6])
            {
                case 0:
                    powerState = BatteryNativeMethods.BatteryPowerDischarging;
                    break;
                case 1:
                case 2:
                    powerState = BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging;
                    break;
                case 3:
                    powerState = BatteryNativeMethods.BatteryPowerOnLine;
                    break;
            }

            if ((report[5] & 0x01) != 0)
            {
                powerState |= BatteryNativeMethods.BatteryPowerCritical;
            }

            return true;
        }

        /// <summary>
        /// Decodes the distinct Battery Voltage and headset ADC charge-state flag layouts.
        /// </summary>
        /// <param name="flags">The voltage feature's charge flags.</param>
        /// <param name="adcVoltage">Whether the flags belong to ADC Measurement.</param>
        /// <param name="powerState">Receives the battery power flags.</param>
        /// <param name="fullyCharged">Receives whether charging has completed.</param>
        /// <returns><see langword="true"/> when the flags indicate an attached battery in a valid charge state.</returns>
        internal static bool TryDecodeVoltageFlags(byte flags, bool adcVoltage, out uint powerState, out bool fullyCharged)
        {
            powerState   = 0;
            fullyCharged = false;

            if (adcVoltage)
            {
                // ADC bit zero denotes battery presence; the remaining flags describe charging state.
                if ((flags & 0x01) == 0 || (flags & 0x08) != 0)
                {
                    return false;
                }

                fullyCharged = (flags & 0x04) != 0;

                powerState   = fullyCharged ? BatteryNativeMethods.BatteryPowerOnLine
                    : (flags & 0x02) != 0 ? BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging
                    : BatteryNativeMethods.BatteryPowerDischarging;
            }
            else
            {
                if ((flags & 0x80) == 0)
                {
                    powerState = BatteryNativeMethods.BatteryPowerDischarging;
                }
                else
                {
                    var state = flags & 0x03;

                    if (state == 3)
                    {
                        return false;
                    }

                    fullyCharged = state == 1;
                    powerState   = BatteryNativeMethods.BatteryPowerOnLine;

                    if (state == 0)
                    {
                        powerState |= BatteryNativeMethods.BatteryPowerCharging;
                    }
                }

                if ((flags & 0x20) != 0)
                {
                    powerState |= BatteryNativeMethods.BatteryPowerCritical;
                }
            }

            return true;
        }

        #endregion
    }
}
