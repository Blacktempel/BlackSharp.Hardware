// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiGamingNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class MsiGamingNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiGamingNct67xxBoardProfile"/> class.
        /// </summary>
        public MsiGamingNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI GAMING NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsMsi(mainboard)
                && ProductContains(mainboard, "GAMING");
        }

        #endregion
    }
}
