// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiMegNct668xBoardProfile"/>.
    /// </summary>
    public sealed class MsiMegNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegNct668xBoardProfile"/> class.
        /// </summary>
        public MsiMegNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateMsiMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI MEG NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsMsi(mainboard)
                && ProductContainsAny(mainboard, "MEG", "GODLIKE", "ACE", "UNIFY");
        }

        #endregion
    }
}
