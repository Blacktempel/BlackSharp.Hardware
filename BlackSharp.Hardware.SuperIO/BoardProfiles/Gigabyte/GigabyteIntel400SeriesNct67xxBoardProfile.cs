// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Provides the GIGABYTE Intel 400-series NCT67xx board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class GigabyteIntel400SeriesNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteIntel400SeriesNct67xxBoardProfile"/> class.
        /// </summary>
        public GigabyteIntel400SeriesNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateGigabyteIntel400SeriesMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "GIGABYTE Intel 400 Series NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsGigabyte(mainboard)
                && ProductContainsAny(mainboard, "Z490", "B460", "H470", "H410");
        }

        #endregion
    }
}
