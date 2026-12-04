// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Intel D54250 mainboard.
    /// </summary>
    public sealed class IntelD54250 : IntelDesktopBoardWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelD54250"/> class.
        /// </summary>
        public IntelD54250()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "D54250";

        #endregion
    }
}
