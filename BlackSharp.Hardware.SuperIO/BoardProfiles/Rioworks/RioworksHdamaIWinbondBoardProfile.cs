// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Rioworks
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="RioworksHdamaIWinbondBoardProfile"/>.
    /// </summary>
    public sealed class RioworksHdamaIWinbondBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="RioworksHdamaIWinbondBoardProfile"/> class.
        /// </summary>
        public RioworksHdamaIWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "RioWorks HDAMA-I Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return LegacyBoardProfileChipSets.Winbond.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "RioWorks") || ProductContains(mainboard, "RioWorks"))
                && (ProductContains(mainboard, "HDAMA-I"));
        }

        #endregion
    }
}
