// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the display chromaticity coordinates implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DisplayChromaticityCoordinates
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayChromaticityCoordinates"/> class.
        /// </summary>
        /// <param name="red">The red used by the operation.</param>
        /// <param name="green">The green used by the operation.</param>
        /// <param name="blue">The blue used by the operation.</param>
        /// <param name="white">The white used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="red"/> is <see langword="null"/>.
        /// </exception>
        public DisplayChromaticityCoordinates(
            ChromaticityCoordinate red,
            ChromaticityCoordinate green,
            ChromaticityCoordinate blue,
            ChromaticityCoordinate white)
        {
            Red   = red   ?? throw new ArgumentNullException(nameof(red  ));
            Green = green ?? throw new ArgumentNullException(nameof(green));
            Blue  = blue  ?? throw new ArgumentNullException(nameof(blue ));
            White = white ?? throw new ArgumentNullException(nameof(white));
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the red.
        /// </summary>
        public ChromaticityCoordinate Red { get; }

        /// <summary>
        /// Gets the green.
        /// </summary>
        public ChromaticityCoordinate Green { get; }

        /// <summary>
        /// Gets the blue.
        /// </summary>
        public ChromaticityCoordinate Blue { get; }

        /// <summary>
        /// Gets the white.
        /// </summary>
        public ChromaticityCoordinate White { get; }

        #endregion
    }
}
