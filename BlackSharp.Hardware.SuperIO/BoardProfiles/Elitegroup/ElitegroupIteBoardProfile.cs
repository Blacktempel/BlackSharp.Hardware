// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Elitegroup
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="ElitegroupIteBoardProfile"/>.
    /// </summary>
    public sealed class ElitegroupIteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ElitegroupIteBoardProfile"/> class.
        /// </summary>
        public ElitegroupIteBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericIteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Elitegroup ITE";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsIteChip(chip)
                && IsElitegroup(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "RS485M-M",
                    "RS480-M",
                    "A85S3",
                    "P55H",
                    "P965T",
                    "PX1",
                    "RS482-M",
                    "A785GM",
                    "A880",
                    "nForce4",
                    "A790GXM",
                    "A890");
        }

        #endregion
    }
}
