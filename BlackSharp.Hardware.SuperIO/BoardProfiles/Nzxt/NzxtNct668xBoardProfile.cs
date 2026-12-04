// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nzxt
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="NzxtNct668xBoardProfile"/>.
    /// </summary>
    public sealed class NzxtNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NzxtNct668xBoardProfile"/> class.
        /// </summary>
        public NzxtNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "NZXT NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsAsrock(mainboard)
                && ProductContainsAny(mainboard, "NZXT", "N7 ");
        }

        #endregion
    }
}
