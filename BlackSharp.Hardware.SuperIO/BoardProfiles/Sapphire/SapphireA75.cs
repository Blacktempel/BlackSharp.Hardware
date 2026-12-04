// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Sapphire A75 mainboard.
    /// </summary>
    public sealed class SapphireA75 : SapphireWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SapphireA75"/> class.
        /// </summary>
        public SapphireA75()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "A75";

        #endregion
    }
}
