// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Hp
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="HpZ800Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class HpZ800Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HpZ800Nct67xxBoardProfile"/> class.
        /// </summary>
        public HpZ800Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateServerMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "HP Z800 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (ProductContains(mainboard, "HP Z800") || (Contains(mainboard.Manufacturer, "HP") && ProductContains(mainboard, "Z800")));
        }

        #endregion
    }
}
