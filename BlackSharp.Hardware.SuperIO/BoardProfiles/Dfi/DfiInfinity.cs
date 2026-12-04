// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Dfi Infinity mainboard.
    /// </summary>
    public sealed class DfiInfinity : DfiWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DfiInfinity"/> class.
        /// </summary>
        public DfiInfinity()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Infinity";

        #endregion
    }
}
