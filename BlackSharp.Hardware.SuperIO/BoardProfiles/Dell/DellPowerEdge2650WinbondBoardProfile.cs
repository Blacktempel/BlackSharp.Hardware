// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dell
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="DellPowerEdge2650WinbondBoardProfile"/>.
    /// </summary>
    public sealed class DellPowerEdge2650WinbondBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DellPowerEdge2650WinbondBoardProfile"/> class.
        /// </summary>
        public DellPowerEdge2650WinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateIntelWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Dell PowerEdge 2650 Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return LegacyBoardProfileChipSets.Winbond.Contains(chip.Identity.Chip)
                && IsDell(mainboard)
                && (ProductContains(mainboard, "PowerEdge 2650"));
        }

        #endregion
    }
}
