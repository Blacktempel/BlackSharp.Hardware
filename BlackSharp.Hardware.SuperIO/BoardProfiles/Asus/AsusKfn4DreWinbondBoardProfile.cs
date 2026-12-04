// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusKfn4DreWinbondBoardProfile"/>.
    /// </summary>
    public sealed class AsusKfn4DreWinbondBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusKfn4DreWinbondBoardProfile"/> class.
        /// </summary>
        public AsusKfn4DreWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateAsusWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS KFN4-DRE Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return LegacyBoardProfileChipSets.Winbond.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && (ProductContains(mainboard, "KFN4-DRE"));
        }

        #endregion
    }
}
