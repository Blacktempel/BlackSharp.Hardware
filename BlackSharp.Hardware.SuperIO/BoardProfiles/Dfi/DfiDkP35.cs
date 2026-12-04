// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Dfi DK P35 mainboard.
    /// </summary>
    public sealed class DfiDkP35 : DfiWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DfiDkP35"/> class.
        /// </summary>
        public DfiDkP35()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "DK P35";

        #endregion
    }
}
