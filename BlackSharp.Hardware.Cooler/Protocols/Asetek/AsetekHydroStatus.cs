// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Protocols.Asetek
{
    /// <summary>
    /// Provides the asetek hydro status implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AsetekHydroStatus
    {
        #region Properties

        /// <summary>
        /// Gets or sets the liquid temperature celsius.
        /// </summary>
        public double? LiquidTemperatureCelsius { get; set; }

        /// <summary>
        /// Gets or sets the fan RPM.
        /// </summary>
        public int? FanRpm { get; set; }

        /// <summary>
        /// Gets or sets the pump RPM.
        /// </summary>
        public int? PumpRpm { get; set; }

        #endregion
    }
}
