// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Abit
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Abit SA7 mainboard.
    /// </summary>
    public sealed class AbitSA7 : AbitWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AbitSA7"/> class.
        /// </summary>
        public AbitSA7()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "SA7";

        #endregion
    }
}
