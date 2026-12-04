// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Sapphire A88 mainboard.
    /// </summary>
    public sealed class SapphireA88 : SapphireWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SapphireA88"/> class.
        /// </summary>
        public SapphireA88()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "A88";

        #endregion
    }
}
