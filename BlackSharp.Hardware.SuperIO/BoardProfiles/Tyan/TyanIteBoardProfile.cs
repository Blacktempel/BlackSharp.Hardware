// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Tyan
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="TyanIteBoardProfile"/>.
    /// </summary>
    public sealed class TyanIteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="TyanIteBoardProfile"/> class.
        /// </summary>
        public TyanIteBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericIteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "TYAN ITE";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsIteChip(chip) && IsTyan(mainboard) && ProductContainsAny(mainboard, "Tiger MPX", "S7025");
        }

        #endregion
    }
}
