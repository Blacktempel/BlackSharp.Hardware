// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusRogRampageNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class AsusRogRampageNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogRampageNct67xxBoardProfile"/> class.
        /// </summary>
        public AsusRogRampageNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsusMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS ROG RAMPAGE NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && ProductContains(mainboard, "RAMPAGE");
        }

        #endregion
    }
}
