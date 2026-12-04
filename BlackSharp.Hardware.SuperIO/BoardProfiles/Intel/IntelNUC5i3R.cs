// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Intel NUC5i3R mainboard.
    /// </summary>
    public sealed class IntelNUC5i3R : IntelDesktopBoardWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelNUC5i3R"/> class.
        /// </summary>
        public IntelNUC5i3R()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "NUC5i3R";

        #endregion
    }
}
