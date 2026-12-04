// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Epox
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Epox 8NPA mainboard.
    /// </summary>
    public sealed class Epox8Npa : EpoxWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Epox8Npa"/> class.
        /// </summary>
        public Epox8Npa()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "8NPA";

        #endregion
    }
}
