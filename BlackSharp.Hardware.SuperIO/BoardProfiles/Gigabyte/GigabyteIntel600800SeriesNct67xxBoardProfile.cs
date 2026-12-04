// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Provides the GIGABYTE Intel 600/800-series NCT67xx board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class GigabyteIntel600800SeriesNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteIntel600800SeriesNct67xxBoardProfile"/> class.
        /// </summary>
        public GigabyteIntel600800SeriesNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateGigabyteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "GIGABYTE Intel 600/700/800 Series NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsGigabyte(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "Z690",
                    "Z790",
                    "Z890",
                    "H610",
                    "H710",
                    "H810",
                    "B660",
                    "B760",
                    "B860",
                    "H670",
                    "H770",
                    "H870");
        }

        #endregion
    }
}
