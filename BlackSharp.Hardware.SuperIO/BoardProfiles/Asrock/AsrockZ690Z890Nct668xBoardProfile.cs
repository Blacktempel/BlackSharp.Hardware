// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsrockZ690Z890Nct668xBoardProfile"/>.
    /// </summary>
    public sealed class AsrockZ690Z890Nct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockZ690Z890Nct668xBoardProfile"/> class.
        /// </summary>
        public AsrockZ690Z890Nct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASRock Z690/Z890 NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "Z690 Aqua",
                    "Z690 Extreme",
                    "Z690 PG Velocita",
                    "Z690 Taichi",
                    "Z690 Phantom Gaming",
                    "Z890 Taichi",
                    "Z890 Nova",
                    "Z890I Nova");
        }

        #endregion
    }
}
