// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsrockCreatorNct668xBoardProfile"/>.
    /// </summary>
    public sealed class AsrockCreatorNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockCreatorNct668xBoardProfile"/> class.
        /// </summary>
        public AsrockCreatorNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock Creator NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContains(mainboard, "Creator");
        }

        #endregion
    }
}
