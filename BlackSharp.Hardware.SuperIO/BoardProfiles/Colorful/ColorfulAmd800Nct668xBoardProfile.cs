// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="ColorfulAmd800Nct668xBoardProfile"/>.
    /// </summary>
    public sealed class ColorfulAmd800Nct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulAmd800Nct668xBoardProfile"/> class.
        /// </summary>
        public ColorfulAmd800Nct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateColorfulMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Colorful AMD 800 Series NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsColorful(mainboard)
                && ProductContainsAny(mainboard, "X870E", "X870", "CVN B850M", "B850M");
        }

        #endregion
    }
}
