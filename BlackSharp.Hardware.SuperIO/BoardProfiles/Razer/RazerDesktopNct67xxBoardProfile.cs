// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Razer
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="RazerDesktopNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class RazerDesktopNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="RazerDesktopNct67xxBoardProfile"/> class.
        /// </summary>
        public RazerDesktopNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Razer Desktop NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Razer") || ProductContains(mainboard, "Razer"))
                && ProductContainsAny(mainboard, "Tomahawk", "Desktop");
        }

        #endregion
    }
}
