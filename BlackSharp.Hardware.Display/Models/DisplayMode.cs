// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the display mode implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DisplayMode
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayMode"/> class.
        /// </summary>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="height">The height used by the operation.</param>
        /// <param name="refreshRateHz">The refresh rate hz used by the operation.</param>
        /// <param name="isInterlaced">The is interlaced used by the operation.</param>
        /// <param name="pixelClockHz">The pixel clock hz used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="width"/> is outside the supported range.
        /// </exception>
        public DisplayMode(
            int width,
            int height,
            double? refreshRateHz,
            bool isInterlaced = false,
            long? pixelClockHz = null,
            DisplayModeSource source = DisplayModeSource.Unknown)
        {
            // Reject physically meaningless timing dimensions before storing the immutable mode;
            // optional pixel clock may remain absent when an OS reports resolution only.
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            if (refreshRateHz <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(refreshRateHz));
            }

            if (pixelClockHz <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pixelClockHz));
            }

            Width         = width;
            Height        = height;
            RefreshRateHz = refreshRateHz;
            IsInterlaced  = isInterlaced;
            PixelClockHz  = pixelClockHz;
            Source        = source;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the width.
        /// </summary>
        public int               Width         { get; }

        /// <summary>
        /// Gets the height.
        /// </summary>
        public int               Height        { get; }

        /// <summary>
        /// Gets the refresh rate hz.
        /// </summary>
        public double?           RefreshRateHz { get; }

        /// <summary>
        /// Gets a value indicating whether the interlaced condition is present.
        /// </summary>
        public bool              IsInterlaced  { get; }

        /// <summary>
        /// Gets the pixel clock hz.
        /// </summary>
        public long?             PixelClockHz  { get; }

        /// <summary>
        /// Gets the source.
        /// </summary>
        public DisplayModeSource Source        { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override string ToString()
        {
            return Format(true);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes to invariant string for the display mode component.
        /// </summary>
        /// <returns>The value produced by to invariant string.</returns>
        internal string ToInvariantString()
        {
            return Format(false);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes format for the display mode component.
        /// </summary>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The value produced by format.</returns>
        private string Format(bool localizeText)
        {
            var result = Width.ToString(CultureInfo.InvariantCulture) + "x" + Height.ToString(CultureInfo.InvariantCulture);

            if (RefreshRateHz.HasValue)
            {
                result += " @ " + RefreshRateHz.Value.ToString("0.###", CultureInfo.InvariantCulture) + " " + HardwareUnits.Hertz;
            }

            if (IsInterlaced)
            {
                result += " " + GetInterlacedText(localizeText);
            }

            return result;
        }

        /// <summary>
        /// Retrieves interlaced text.
        /// </summary>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The requested interlaced text.</returns>
        private static string GetInterlacedText(bool localizeText)
        {
            if (localizeText)
            {
                return DisplayTextTranslation.GetText(DisplayTextKey.Interlaced);
            }

            return DisplayTextTranslation.GetInvariantText(DisplayTextKey.Interlaced);
        }

        #endregion
    }
}
