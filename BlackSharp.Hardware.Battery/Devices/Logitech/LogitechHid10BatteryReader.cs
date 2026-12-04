// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Battery.Interop;
using System.Diagnostics;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Battery.Provider.BatteryHardwareProvider>;

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Reads the percentage battery register of peripherals that explicitly identify as HID++ 1.0.
    /// </summary>
    internal sealed class LogitechHid10BatteryReader : ILogitechBatteryStatusReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a reader for an already verified HID++ 1.0 receiver slot.
        /// </summary>
        /// <param name="connection">The shared report stream.</param>
        /// <param name="deviceIndex">The addressed peripheral's receiver slot.</param>
        internal LogitechHid10BatteryReader(LogitechHidConnection connection, byte deviceIndex)
        {
            _connection  = connection;
            _deviceIndex = deviceIndex;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Selects HID++ 1.0 read-register requests.
        /// </summary>
        private const byte ReadRegister = 0x81;

        /// <summary>
        /// Selects the percentage-bearing battery-charge register.
        /// </summary>
        private const byte BatteryChargeRegister = 0x0D;

        /// <summary>
        /// Elapsed-time limit, in milliseconds, for matching a battery reply.
        /// </summary>
        private const int TimeoutMilliseconds = 500;

        /// <summary>
        /// Shares the connection owned by the battery wrapper.
        /// </summary>
        private readonly LogitechHidConnection _connection;

        /// <summary>
        /// Addresses the peripheral represented by this battery.
        /// </summary>
        private readonly byte _deviceIndex;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryRead(out double? chargeLevel, out uint powerState)
        {
            chargeLevel = null;
            powerState  = 0;

            _connection.WriteReport(new byte[] { 0x10, _deviceIndex, ReadRegister, BatteryChargeRegister, 0, 0, 0 });

            var report = new byte[_connection.MaximumInputReportLength];
            var timer  = Stopwatch.StartNew();

            // Match the addressed register reply among interleaved receiver reports.
            while (timer.ElapsedMilliseconds < TimeoutMilliseconds)
            {
                _connection.Stream.ReadTimeout = Math.Max(1, TimeoutMilliseconds - (int)timer.ElapsedMilliseconds);

                int length = _connection.Stream.Read(report, 0, report.Length);

                if (length == 0)
                {
                    return false;
                }

                if (length < 7 || (report[0] != 0x10 && report[0] != 0x11) || report[1] != _deviceIndex)
                {
                    continue;
                }

                if (report[2] == 0x8F && report[3] == ReadRegister && report[4] == BatteryChargeRegister)
                {
                    return false;
                }

                if (report[2] != ReadRegister || report[3] != BatteryChargeRegister)
                {
                    continue;
                }

                if (report[4] > 100)
                {
                    return false;
                }

                switch (report[6] & 0xF0)
                {
                    case 0x30:
                        powerState = BatteryNativeMethods.BatteryPowerDischarging;
                        break;
                    case 0x50:
                        powerState = BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging;
                        break;
                    case 0x90:
                        powerState = BatteryNativeMethods.BatteryPowerOnLine;
                        break;
                    default:
                        return false;
                }

                chargeLevel = report[4];

                HardwareLog.Logger.Log(LogLevel.Trace, nameof(LogitechHid10BatteryReader),
                    $"HID++ 1.0 battery slot 0x{_deviceIndex:X2}: percentage={chargeLevel}, state=0x{powerState:X8}.");

                return true;
            }

            return false;
        }

        #endregion
    }
}
