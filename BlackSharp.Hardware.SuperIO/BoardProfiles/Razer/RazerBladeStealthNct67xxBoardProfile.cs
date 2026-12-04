// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Razer
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="RazerBladeStealthNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class RazerBladeStealthNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="RazerBladeStealthNct67xxBoardProfile"/> class.
        /// </summary>
        public RazerBladeStealthNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateMobileMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Razer Blade Stealth NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (ProductContains(mainboard, "Razer Blade Stealth") || (Contains(mainboard.Manufacturer, "Razer") && ProductContains(mainboard, "Blade Stealth")));
        }

        #endregion
    }
}
