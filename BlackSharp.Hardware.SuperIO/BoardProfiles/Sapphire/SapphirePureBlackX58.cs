// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Sapphire PURE BLACK X58 mainboard.
    /// </summary>
    public sealed class SapphirePureBlackX58 : SapphireWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SapphirePureBlackX58"/> class.
        /// </summary>
        public SapphirePureBlackX58()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "PURE BLACK X58";

        #endregion
    }
}
