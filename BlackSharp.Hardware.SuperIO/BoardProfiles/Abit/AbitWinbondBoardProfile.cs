// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Abit
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AbitWinbondBoardProfile"/>.
    /// </summary>
    public sealed class AbitWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AbitWinbondBoardProfile"/> class.
        /// </summary>
        public AbitWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ABIT Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsAbit(mainboard)
                && ProductContainsAny(mainboard, "IP35", "IX38", "IX48", "Fatal1ty", "AN8", "KN8", "AW9D");
        }

        #endregion
    }
}
