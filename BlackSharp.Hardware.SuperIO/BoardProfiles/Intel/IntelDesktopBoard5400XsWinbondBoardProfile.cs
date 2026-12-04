// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Provides the Intel desktop board 5400 xs Winbond board profile implementation used by the hardware monitoring
    /// system.
    /// </summary>
    public sealed class IntelDesktopBoard5400XsWinbondBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDesktopBoard5400XsWinbondBoardProfile"/> class.
        /// </summary>
        public IntelDesktopBoard5400XsWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateIntelWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Intel 5400XS Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return LegacyBoardProfileChipSets.Winbond.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Intel") || ProductContains(mainboard, "Intel"))
                && (ProductContains(mainboard, "D5400XS"));
        }

        #endregion
    }
}
