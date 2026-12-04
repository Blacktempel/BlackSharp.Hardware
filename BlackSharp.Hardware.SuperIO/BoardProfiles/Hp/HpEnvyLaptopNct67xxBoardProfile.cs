// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Hp
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="HpEnvyLaptopNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class HpEnvyLaptopNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HpEnvyLaptopNct67xxBoardProfile"/> class.
        /// </summary>
        public HpEnvyLaptopNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateMobileMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "HP ENVY Laptop NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (ProductContains(mainboard, "HP ENVY Laptop") || (Contains(mainboard.Manufacturer, "HP") && ProductContains(mainboard, "ENVY Laptop")));
        }

        #endregion
    }
}
