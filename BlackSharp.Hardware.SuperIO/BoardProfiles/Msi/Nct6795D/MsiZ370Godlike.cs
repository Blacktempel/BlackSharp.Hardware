// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiZ370Godlike"/>.
    /// </summary>
    public sealed class MsiZ370Godlike : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ370Godlike"/> class.
        /// </summary>
        public MsiZ370Godlike()
            : base(MsiNct6795DMappings.CreateZ370GodlikeMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI Z370 GODLIKE";

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsNct679xChip(chip)
                && IsMsi(mainboard)
                && (
                    ProductContainsAny(mainboard, "MS-7A98", "7A98")
                 || ProductContains(mainboard, "Z370") && ProductContains(mainboard, "GODLIKE")
                );
        }

        #endregion
    }
}
