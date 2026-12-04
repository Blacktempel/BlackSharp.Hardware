// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsrockIntelZ77X79Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class AsrockIntelZ77X79Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockIntelZ77X79Nct67xxBoardProfile"/> class.
        /// </summary>
        public AsrockIntelZ77X79Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock Z77/X79 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(mainboard, "Z77 Extreme", "Z77 OC Formula", "X79 Extreme", "X79 Pro");
        }

        #endregion
    }
}
