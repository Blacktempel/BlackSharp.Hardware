// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="ColorfulAmd800Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class ColorfulAmd800Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulAmd800Nct67xxBoardProfile"/> class.
        /// </summary>
        public ColorfulAmd800Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateColorfulModernMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Colorful AMD 800 Series NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsColorful(mainboard)
                && ProductContainsAny(mainboard, "X870E", "X870", "CVN B850M", "B850M");
        }

        #endregion
    }
}
