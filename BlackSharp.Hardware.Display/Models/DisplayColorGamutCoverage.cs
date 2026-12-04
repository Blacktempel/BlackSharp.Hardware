// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the display color gamut coverage implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DisplayColorGamutCoverage
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayColorGamutCoverage"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="coveragePercent">The coverage percent used by the operation.</param>
        public DisplayColorGamutCoverage(string name, double coveragePercent)
        {
            Name            = name ?? string.Empty;
            CoveragePercent = coveragePercent;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the coverage percent.
        /// </summary>
        public double CoveragePercent { get; }

        #endregion
    }
}
