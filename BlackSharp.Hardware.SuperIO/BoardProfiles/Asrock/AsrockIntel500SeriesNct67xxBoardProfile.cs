// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the ASRock Intel 500-series NCT67xx board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class AsrockIntel500SeriesNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockIntel500SeriesNct67xxBoardProfile"/> class.
        /// </summary>
        public AsrockIntel500SeriesNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock Intel 500 Series NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "Z490 Taichi",
                    "Z590 PG Velocita",
                    "Z590 Pro4",
                    "Z590M Pro4",
                    "Z590 Steel Legend",
                    "Z590 Extreme",
                    "Z590 Phantom Gaming");
        }

        #endregion
    }
}
