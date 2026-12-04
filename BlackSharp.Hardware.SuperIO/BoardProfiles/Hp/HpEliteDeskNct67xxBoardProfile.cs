// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Hp
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="HpEliteDeskNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class HpEliteDeskNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HpEliteDeskNct67xxBoardProfile"/> class.
        /// </summary>
        public HpEliteDeskNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "HP EliteDesk NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "HP") || Contains(mainboard.Manufacturer, "Hewlett"))
                && ProductContainsAny(mainboard, "EliteDesk", "ProDesk");
        }

        #endregion
    }
}
