// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Jw
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="JwIteBoardProfile"/>.
    /// </summary>
    public sealed class JwIteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JwIteBoardProfile"/> class.
        /// </summary>
        public JwIteBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericIteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "JW Electronics ITE";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsIteChip(chip) && IsJw(mainboard) && ProductContains(mainboard, "PX975X");
        }

        #endregion
    }
}
