// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Intel DZ68BC mainboard.
    /// </summary>
    public sealed class IntelDz68Bc : IntelDesktopBoardWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDz68Bc"/> class.
        /// </summary>
        public IntelDz68Bc()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "DZ68BC";

        #endregion
    }
}
