// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="ColorfulIgameNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class ColorfulIgameNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulIgameNct67xxBoardProfile"/> class.
        /// </summary>
        public ColorfulIgameNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateColorfulModernMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Colorful iGame/CVN NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsColorful(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "CVN Z790D5",
                    "iGame Z790D5 Vulcan",
                    "iGame Z790D5 Neptune",
                    "iGame Z890",
                    "iGame B860M Ultra");
        }

        #endregion
    }
}
