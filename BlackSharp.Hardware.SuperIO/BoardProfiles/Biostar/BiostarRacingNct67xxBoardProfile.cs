// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Biostar
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="BiostarRacingNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class BiostarRacingNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="BiostarRacingNct67xxBoardProfile"/> class.
        /// </summary>
        public BiostarRacingNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateBiostarMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "BIOSTAR Racing NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsBiostar(mainboard)
                && ProductContains(mainboard, "Racing");
        }

        #endregion
    }
}
