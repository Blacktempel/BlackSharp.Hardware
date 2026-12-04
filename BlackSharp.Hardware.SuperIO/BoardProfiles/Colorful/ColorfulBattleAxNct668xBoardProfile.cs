// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="ColorfulBattleAxNct668xBoardProfile"/>.
    /// </summary>
    public sealed class ColorfulBattleAxNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulBattleAxNct668xBoardProfile"/> class.
        /// </summary>
        public ColorfulBattleAxNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateColorfulMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Colorful Battle-AX NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsColorful(mainboard)
                && ProductContainsAny(mainboard, "Battle-AX", "Battle AX");
        }

        #endregion
    }
}
