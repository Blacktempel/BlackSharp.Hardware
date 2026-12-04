// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="ColorfulIgameNct668xBoardProfile"/>.
    /// </summary>
    public sealed class ColorfulIgameNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulIgameNct668xBoardProfile"/> class.
        /// </summary>
        public ColorfulIgameNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateColorfulMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Colorful iGame/CVN NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsColorful(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "Battle-AX B850M",
                    "CVN B850",
                    "CVN X870",
                    "iGame X870",
                    "CVN Z790D5",
                    "iGame Z790D5 Vulcan",
                    "iGame Z790D5 Neptune",
                    "iGame Z890",
                    "iGame B860M Ultra");
        }

        #endregion
    }
}
