// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Jetway
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="JetwayWinbondBoardProfile"/>.
    /// </summary>
    public sealed class JetwayWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JetwayWinbondBoardProfile"/> class.
        /// </summary>
        public JetwayWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Jetway Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsJetway(mainboard)
                && ProductContainsAny(mainboard, "HA", "JNF", "M26", "PA78");
        }

        #endregion
    }
}
