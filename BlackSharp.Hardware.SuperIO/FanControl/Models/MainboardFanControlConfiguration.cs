// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.FanControl.Models
{
    /// <summary>
    /// Specifies configuration used by the mainboard fan control component.
    /// </summary>
    public sealed class MainboardFanControlConfiguration
    {
        #region Properties

        /// <summary>
        /// Gets or sets the temperature source raw.
        /// </summary>
        public byte? TemperatureSourceRaw { get; set; }

        /// <summary>
        /// Gets or sets the target temperature raw.
        /// </summary>
        public byte? TargetTemperatureRaw { get; set; }

        /// <summary>
        /// Gets or sets the target temperature celsius.
        /// </summary>
        public double? TargetTemperatureCelsius { get; set; }

        /// <summary>
        /// Gets or sets the step up time raw.
        /// </summary>
        public byte? StepUpTimeRaw { get; set; }

        /// <summary>
        /// Gets or sets the step down time raw.
        /// </summary>
        public byte? StepDownTimeRaw { get; set; }

        /// <summary>
        /// Gets or sets the stop output raw.
        /// </summary>
        public byte? StopOutputRaw { get; set; }

        /// <summary>
        /// Gets or sets the stop output percent.
        /// </summary>
        public double? StopOutputPercent { get; set; }

        /// <summary>
        /// Gets or sets the start output raw.
        /// </summary>
        public byte? StartOutputRaw { get; set; }

        /// <summary>
        /// Gets or sets the start output percent.
        /// </summary>
        public double? StartOutputPercent { get; set; }

        /// <summary>
        /// Gets or sets the stop time raw.
        /// </summary>
        public byte? StopTimeRaw { get; set; }

        /// <summary>
        /// Gets or sets the critical temperature raw.
        /// </summary>
        public byte? CriticalTemperatureRaw { get; set; }

        /// <summary>
        /// Gets or sets the critical temperature celsius.
        /// </summary>
        public double? CriticalTemperatureCelsius { get; set; }

        #endregion
    }
}
