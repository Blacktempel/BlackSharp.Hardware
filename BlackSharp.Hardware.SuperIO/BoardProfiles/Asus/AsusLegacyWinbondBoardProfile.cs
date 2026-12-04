// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusLegacyWinbondBoardProfile"/>.
    /// </summary>
    public sealed class AsusLegacyWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusLegacyWinbondBoardProfile"/> class.
        /// </summary>
        public AsusLegacyWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateAsusWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS legacy Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsAsus(mainboard)
                && ProductContainsAny(mainboard, "P5E", "Rampage Formula", "P4C800");
        }

        #endregion
    }
}
