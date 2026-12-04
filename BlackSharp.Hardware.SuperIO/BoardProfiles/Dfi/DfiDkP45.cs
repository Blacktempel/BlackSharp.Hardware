// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Dfi DK P45 mainboard.
    /// </summary>
    public sealed class DfiDkP45 : DfiWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DfiDkP45"/> class.
        /// </summary>
        public DfiDkP45()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "DK P45";

        #endregion
    }
}
