// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Protocols.Gigabyte
{
    /// <summary>
    /// Holds one validated status report from an AORUS WATERFORCE X cooler.
    /// </summary>
    internal sealed class GigabyteWaterforceXStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes the measured values from a complete status report.
        /// </summary>
        /// <param name="fanRPM">The radiator fan speed in RPM.</param>
        /// <param name="pumpRPM">The pump speed in RPM.</param>
        /// <param name="fanDutyPercent">The reported fan duty percentage.</param>
        /// <param name="pumpDutyPercent">The reported pump duty percentage.</param>
        /// <param name="coolantCelsius">The liquid temperature in Celsius.</param>
        internal GigabyteWaterforceXStatus(int fanRPM, int pumpRPM, int fanDutyPercent, int pumpDutyPercent, double coolantCelsius)
        {
            FanRPM          = fanRPM;
            PumpRPM         = pumpRPM;
            FanDutyPercent  = fanDutyPercent;
            PumpDutyPercent = pumpDutyPercent;
            CoolantCelsius  = coolantCelsius;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the measured radiator fan speed in RPM.
        /// </summary>
        internal int FanRPM { get; }

        /// <summary>
        /// Gets the measured pump speed in RPM.
        /// </summary>
        internal int PumpRPM { get; }

        /// <summary>
        /// Gets the reported fan duty percentage.
        /// </summary>
        internal int FanDutyPercent { get; }

        /// <summary>
        /// Gets the reported pump duty percentage.
        /// </summary>
        internal int PumpDutyPercent { get; }

        /// <summary>
        /// Gets the coolant temperature in Celsius.
        /// </summary>
        internal double CoolantCelsius { get; }

        #endregion
    }
}
