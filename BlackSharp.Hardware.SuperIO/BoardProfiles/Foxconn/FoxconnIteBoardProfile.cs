// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Foxconn
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="FoxconnIteBoardProfile"/>.
    /// </summary>
    public sealed class FoxconnIteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="FoxconnIteBoardProfile"/> class.
        /// </summary>
        public FoxconnIteBoardProfile()
            : base(LegacyBoardProfileMappings.CreateGenericIteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Foxconn ITE";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsIteChip(chip)
                && IsFoxconn(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "BlackOps",
                    "MARS",
                    "C55A",
                    "975",
                    "MCP73",
                    "A79A",
                    "MCP7A",
                    "RD790",
                    "BLOODRAGE",
                    "Flaming Blade",
                    "RS690",
                    "N570",
                    "RS780",
                    "RS880",
                    "H67S");
        }

        #endregion
    }
}
