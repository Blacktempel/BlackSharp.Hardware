// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Abit
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Abit KN8 mainboard.
    /// </summary>
    public sealed class AbitKn8 : AbitWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AbitKn8"/> class.
        /// </summary>
        public AbitKn8()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "KN8";

        #endregion
    }
}
