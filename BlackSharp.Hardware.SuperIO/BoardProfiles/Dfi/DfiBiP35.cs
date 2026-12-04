// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Dfi BI P35 mainboard.
    /// </summary>
    public sealed class DfiBiP35 : DfiWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DfiBiP35"/> class.
        /// </summary>
        public DfiBiP35()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "BI P35";

        #endregion
    }
}
