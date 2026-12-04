// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Colorful BATTLE-AX B850M-PLUS mainboard.
    /// </summary>
    public sealed class ColorfulBattleAxB850MPlus : ColorfulNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulBattleAxB850MPlus"/> class.
        /// </summary>
        public ColorfulBattleAxB850MPlus()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateColorfulModernNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "BATTLE-AX B850M-PLUS";

        #endregion
    }
}
