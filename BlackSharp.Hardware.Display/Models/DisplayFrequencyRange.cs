// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the display frequency range implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DisplayFrequencyRange
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayFrequencyRange"/> class.
        /// </summary>
        /// <param name="minimumVerticalHz">The minimum vertical hz used by the operation.</param>
        /// <param name="maximumVerticalHz">The maximum vertical hz used by the operation.</param>
        /// <param name="minimumHorizontalKHz">The minimum horizontal K hz used by the operation.</param>
        /// <param name="maximumHorizontalKHz">The maximum horizontal K hz used by the operation.</param>
        /// <param name="maximumPixelClockMHz">The maximum pixel clock M hz used by the operation.</param>
        public DisplayFrequencyRange(
            double? minimumVerticalHz,
            double? maximumVerticalHz,
            double? minimumHorizontalKHz,
            double? maximumHorizontalKHz,
            double? maximumPixelClockMHz)
        {
            MinimumVerticalHz    = minimumVerticalHz;
            MaximumVerticalHz    = maximumVerticalHz;
            MinimumHorizontalKHz = minimumHorizontalKHz;
            MaximumHorizontalKHz = maximumHorizontalKHz;
            MaximumPixelClockMHz = maximumPixelClockMHz;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the minimum vertical hz.
        /// </summary>
        public double? MinimumVerticalHz { get; }

        /// <summary>
        /// Gets the maximum vertical hz.
        /// </summary>
        public double? MaximumVerticalHz { get; }

        /// <summary>
        /// Gets the minimum horizontal K hz.
        /// </summary>
        public double? MinimumHorizontalKHz { get; }

        /// <summary>
        /// Gets the maximum horizontal K hz.
        /// </summary>
        public double? MaximumHorizontalKHz { get; }

        /// <summary>
        /// Gets the maximum pixel clock M hz.
        /// </summary>
        public double? MaximumPixelClockMHz { get; }

        #endregion
    }
}
