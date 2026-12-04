// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Intel DH77 mainboard.
    /// </summary>
    public sealed class IntelDh77 : IntelDesktopBoardWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDh77"/> class.
        /// </summary>
        public IntelDh77()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "DH77";

        #endregion
    }
}
