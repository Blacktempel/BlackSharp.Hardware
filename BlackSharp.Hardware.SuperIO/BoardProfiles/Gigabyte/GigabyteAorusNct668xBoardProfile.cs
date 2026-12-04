// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="GigabyteAorusNct668xBoardProfile"/>.
    /// </summary>
    public sealed class GigabyteAorusNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteAorusNct668xBoardProfile"/> class.
        /// </summary>
        public GigabyteAorusNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateGigabyteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "GIGABYTE AORUS NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsGigabyte(mainboard)
                && (
                    ProductContains(mainboard, "AORUS")
                );
        }

        #endregion
    }
}
