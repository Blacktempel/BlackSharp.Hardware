// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Epox
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Epox 9NPA7 mainboard.
    /// </summary>
    public sealed class Epox9Npa7 : EpoxWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Epox9Npa7"/> class.
        /// </summary>
        public Epox9Npa7()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "9NPA7";

        #endregion
    }
}
