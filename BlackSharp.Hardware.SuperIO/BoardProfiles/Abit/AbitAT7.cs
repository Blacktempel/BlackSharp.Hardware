// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Abit
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Abit AT7 mainboard.
    /// </summary>
    public sealed class AbitAT7 : AbitWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AbitAT7"/> class.
        /// </summary>
        public AbitAT7()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "AT7";

        #endregion
    }
}
