// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Shuttle
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="ShuttleIteBoardProfile"/>.
    /// </summary>
    public sealed class ShuttleIteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ShuttleIteBoardProfile"/> class.
        /// </summary>
        public ShuttleIteBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericIteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Shuttle ITE";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsIteChip(chip)
                && IsShuttle(mainboard)
                && ProductContainsAny(mainboard, "S7025", "780G", "790G");
        }

        #endregion
    }
}
