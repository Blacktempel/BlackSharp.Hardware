// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nzxt
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="NzxtIntelNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class NzxtIntelNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NzxtIntelNct67xxBoardProfile"/> class.
        /// </summary>
        public NzxtIntelNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "NZXT Intel NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(mainboard, "N7 Z", "N5 Z", "N7 B", "N5 B");
        }

        #endregion
    }
}
