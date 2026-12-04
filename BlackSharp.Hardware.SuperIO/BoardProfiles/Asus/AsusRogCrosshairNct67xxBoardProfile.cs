// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusRogCrosshairNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class AsusRogCrosshairNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogCrosshairNct67xxBoardProfile"/> class.
        /// </summary>
        public AsusRogCrosshairNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsusMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS ROG CROSSHAIR NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "CROSSHAIR VI EXTREME",
                    "CROSSHAIR VII",
                    "CROSSHAIR VIII",
                    "CROSSHAIR X670E",
                    "CROSSHAIR X870E",
                    "CROSSHAIR X870");
        }

        #endregion
    }
}
