// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.FanControl.Models
{
    /// <summary>
    /// Provides the mainboard fan control curve point implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MainboardFanControlCurvePoint
    {
        #region Properties

        /// <summary>
        /// Gets or sets the point index.
        /// </summary>
        public int PointIndex { get; set; }

        /// <summary>
        /// Gets or sets the temperature register.
        /// </summary>
        public ushort TemperatureRegister { get; set; }

        /// <summary>
        /// Gets or sets the output register.
        /// </summary>
        public ushort OutputRegister { get; set; }

        /// <summary>
        /// Gets or sets the temperature raw.
        /// </summary>
        public byte? TemperatureRaw { get; set; }

        /// <summary>
        /// Gets or sets the temperature celsius.
        /// </summary>
        public double? TemperatureCelsius { get; set; }

        /// <summary>
        /// Gets or sets the output raw.
        /// </summary>
        public byte? OutputRaw { get; set; }

        /// <summary>
        /// Gets or sets the output percent.
        /// </summary>
        public double? OutputPercent { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether write can be performed.
        /// </summary>
        public bool CanWrite { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the monotonic with previous point condition is present.
        /// </summary>
        public bool IsMonotonicWithPreviousPoint { get; set; }

        #endregion
    }
}
