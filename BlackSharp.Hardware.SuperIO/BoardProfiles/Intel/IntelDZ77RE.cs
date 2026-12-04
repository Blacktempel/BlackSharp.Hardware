// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Intel DZ77RE mainboard.
    /// </summary>
    public sealed class IntelDZ77RE : IntelDesktopBoardWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDZ77RE"/> class.
        /// </summary>
        public IntelDZ77RE()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "DZ77RE";

        #endregion
    }
}
