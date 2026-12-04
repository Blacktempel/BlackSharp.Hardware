// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="SapphireWinbondBoardProfile"/>.
    /// </summary>
    public sealed class SapphireWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SapphireWinbondBoardProfile"/> class.
        /// </summary>
        public SapphireWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Sapphire Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsSapphire(mainboard)
                && ProductContainsAny(mainboard, "PURE", "PC-AM2", "PI-AM3", "A75", "A88");
        }

        #endregion
    }
}
