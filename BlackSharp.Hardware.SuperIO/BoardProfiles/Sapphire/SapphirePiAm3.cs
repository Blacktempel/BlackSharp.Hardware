// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Sapphire PI-AM3 mainboard.
    /// </summary>
    public sealed class SapphirePiAm3 : SapphireWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SapphirePiAm3"/> class.
        /// </summary>
        public SapphirePiAm3()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "PI-AM3";

        #endregion
    }
}
