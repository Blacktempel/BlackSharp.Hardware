// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the ASRock AMD 500-series reference NCT67xx board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class AsrockAmd500ReferenceNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockAmd500ReferenceNct67xxBoardProfile"/> class.
        /// </summary>
        public AsrockAmd500ReferenceNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock AMD 500 Series reference NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "X570 Taichi Razer",
                    "X570 PG Velocita",
                    "B550 Steel Legend",
                    "B550 Extreme4",
                    "B550 PG Velocita");
        }

        #endregion
    }
}
