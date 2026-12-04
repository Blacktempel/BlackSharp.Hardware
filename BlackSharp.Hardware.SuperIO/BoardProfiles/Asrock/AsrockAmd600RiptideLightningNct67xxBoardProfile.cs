// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the ASRock AMD 600/800-series Riptide/Lightning NCT67xx board profile used by the hardware
    /// monitoring system.
    /// </summary>
    public sealed class AsrockAmd600RiptideLightningNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockAmd600RiptideLightningNct67xxBoardProfile"/> class.
        /// </summary>
        public AsrockAmd600RiptideLightningNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock AMD 600/800 Riptide/Lightning NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "B650E PG Riptide",
                    "B650 PG Lightning",
                    "B650E PG-ITX",
                    "B650I Lightning",
                    "A620I Lightning",
                    "B850I Lightning",
                    "B850 Riptide",
                    "X870 Riptide");
        }

        #endregion
    }
}
