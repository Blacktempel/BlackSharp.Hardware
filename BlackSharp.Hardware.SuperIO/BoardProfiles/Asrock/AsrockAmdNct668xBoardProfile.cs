// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsrockAmdNct668xBoardProfile"/>.
    /// </summary>
    public sealed class AsrockAmdNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockAmdNct668xBoardProfile"/> class.
        /// </summary>
        public AsrockAmdNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock AMD AM5 NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "X670E Taichi",
                    "X670E Pro RS",
                    "X670E Steel Legend",
                    "B650E Taichi",
                    "B650 LiveMixer",
                    "B650 Pro RS",
                    "B650 Steel Legend",
                    "B650 PG Lightning",
                    "B650E PG Riptide",
                    "B650E PG-ITX",
                    "B650E Steel Legend",
                    "B650I Lightning",
                    "A620I Lightning",
                    "X870E Taichi",
                    "X870E Nova",
                    "X870 Steel Legend",
                    "X870 Riptide",
                    "B850 LiveMixer",
                    "B850 Riptide",
                    "B850 Steel Legend",
                    "B850I Lightning");
        }

        #endregion
    }
}
