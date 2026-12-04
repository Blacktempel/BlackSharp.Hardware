// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Evga
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="EvgaWinbondBoardProfile"/>.
    /// </summary>
    public sealed class EvgaWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EvgaWinbondBoardProfile"/> class.
        /// </summary>
        public EvgaWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "EVGA Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsEvga(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "W555",
                    "X58",
                    "P55",
                    "Z170",
                    "Z270",
                    "Z370",
                    "Z390",
                    "Z490",
                    "Z590",
                    "Z690",
                    "Z790");
        }

        #endregion
    }
}
