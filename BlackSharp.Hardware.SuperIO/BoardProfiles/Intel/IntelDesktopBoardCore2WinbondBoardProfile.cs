// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Provides the Intel desktop board core 2 Winbond board profile implementation used by the hardware monitoring
    /// system.
    /// </summary>
    public sealed class IntelDesktopBoardCore2WinbondBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDesktopBoardCore2WinbondBoardProfile"/> class.
        /// </summary>
        public IntelDesktopBoardCore2WinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateIntelWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Intel Core 2 Desktop Board Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return LegacyBoardProfileChipSets.Winbond.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Intel")
                 || ProductContains(mainboard, "Intel"))
                && ProductContainsAny(mainboard, "D975XBX", "DX38BT", "DX48BT", "DX58SO");
        }

        #endregion
    }
}
