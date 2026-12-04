// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Albatron
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AlbatronIteBoardProfile"/>.
    /// </summary>
    public sealed class AlbatronIteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AlbatronIteBoardProfile"/> class.
        /// </summary>
        public AlbatronIteBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericIteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Albatron ITE";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsIteChip(chip) && IsAlbatron(mainboard) && ProductContains(mainboard, "GF6110");
        }

        #endregion
    }
}
