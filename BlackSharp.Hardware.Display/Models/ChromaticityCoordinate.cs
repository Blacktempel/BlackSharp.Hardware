// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the chromaticity coordinate implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class ChromaticityCoordinate
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ChromaticityCoordinate"/> class.
        /// </summary>
        /// <param name="x">The x used by the operation.</param>
        /// <param name="y">The y used by the operation.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="x"/> is outside the supported range.
        /// </exception>
        public ChromaticityCoordinate(double x, double y)
        {
            if (!SensorValue.IsValid(x)
             || x < 0
             || x > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(x));
            }

            if (!SensorValue.IsValid(y)
             || y < 0
             || y > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(y));
            }

            X = x;
            Y = y;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the X.
        /// </summary>
        public double X { get; }

        /// <summary>
        /// Gets the Y.
        /// </summary>
        public double Y { get; }

        #endregion
    }
}
