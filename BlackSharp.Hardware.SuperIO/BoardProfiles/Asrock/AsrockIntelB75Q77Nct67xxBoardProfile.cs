// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsrockIntelB75Q77Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class AsrockIntelB75Q77Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockIntelB75Q77Nct67xxBoardProfile"/> class.
        /// </summary>
        public AsrockIntelB75Q77Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock B75/Q77/P75 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(mainboard, "B75 Pro", "Q77 Pro", "P75 Pro");
        }

        #endregion
    }
}
