// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the ASRock A55/A75/FM2 NCT67xx board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class AsrockAmdA55A75Fm2Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockAmdA55A75Fm2Nct67xxBoardProfile"/> class.
        /// </summary>
        public AsrockAmdA55A75Fm2Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock A55/A75/FM2 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "A55iCafe",
                    "A55 Pro",
                    "A75 Extreme",
                    "A75 Pro",
                    "A75M-GE",
                    "FM2A75",
                    "FM2A85X");
        }

        #endregion
    }
}
