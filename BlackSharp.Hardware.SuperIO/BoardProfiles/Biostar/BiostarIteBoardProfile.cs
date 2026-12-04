// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Biostar
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="BiostarIteBoardProfile"/>.
    /// </summary>
    public sealed class BiostarIteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="BiostarIteBoardProfile"/> class.
        /// </summary>
        public BiostarIteBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericIteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "BIOSTAR ITE";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsIteChip(chip)
                && IsBiostar(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "A68H",
                    "760G",
                    "TA970",
                    "TA990",
                    "A880",
                    "A785",
                    "A780",
                    "A770",
                    "GF8200",
                    "GF8100");
        }

        #endregion
    }
}
