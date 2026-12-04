// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="DfiWinbondBoardProfile"/>.
    /// </summary>
    public sealed class DfiWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DfiWinbondBoardProfile"/> class.
        /// </summary>
        public DfiWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "DFI Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsDfi(mainboard)
                && ProductContainsAny(mainboard, "LANPARTY", "Infinity", "Blood-Iron");
        }

        #endregion
    }
}
