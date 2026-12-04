// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiX370Series"/>.
    /// </summary>
    public sealed class MsiX370Series : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX370Series"/> class.
        /// </summary>
        public MsiX370Series()
            : base
            (MsiNct6795DMappings.CreateX370SeriesMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI X370 Series";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsNct679xChip(chip)
                && IsMsi(mainboard)
                && (
                    ProductContains(mainboard, "X370")
                );
        }

        #endregion
    }
}
