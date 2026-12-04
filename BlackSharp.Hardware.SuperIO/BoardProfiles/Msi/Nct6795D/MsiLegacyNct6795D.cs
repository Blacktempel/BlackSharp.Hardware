// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiLegacyNct6795D"/>.
    /// </summary>
    public sealed class MsiLegacyNct6795D : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiLegacyNct6795D"/> class.
        /// </summary>
        public MsiLegacyNct6795D()
            : base
            (MsiNct6795DMappings.CreateLegacyDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI legacy NCT6795D";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsNct679xChip(chip)
                && IsMsi(mainboard)
                && ProductContainsAny(mainboard, "X99", "Z170", "H170", "B150", "X399");
        }

        #endregion
    }
}
