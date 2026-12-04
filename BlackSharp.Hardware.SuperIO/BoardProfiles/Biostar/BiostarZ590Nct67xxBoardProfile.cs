// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Biostar
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="BiostarZ590Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class BiostarZ590Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="BiostarZ590Nct67xxBoardProfile"/> class.
        /// </summary>
        public BiostarZ590Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateBiostarZ590Mappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Biostar Z590 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsBiostar(mainboard)
                && ProductContains(mainboard, "Z590");
        }

        #endregion
    }
}
