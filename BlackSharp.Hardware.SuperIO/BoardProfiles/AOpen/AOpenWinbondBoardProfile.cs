// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.AOpen
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AOpenWinbondBoardProfile"/>.
    /// </summary>
    public sealed class AOpenWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AOpenWinbondBoardProfile"/> class.
        /// </summary>
        public AOpenWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "AOpen Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsAOpen(mainboard)
                && ProductContainsAny(mainboard, "i915", "i945", "i975", "AX4", "AX6", "AX45", "AK79");
        }

        #endregion
    }
}
