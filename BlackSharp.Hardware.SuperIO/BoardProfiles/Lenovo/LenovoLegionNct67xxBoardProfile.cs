// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Lenovo
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="LenovoLegionNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class LenovoLegionNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LenovoLegionNct67xxBoardProfile"/> class.
        /// </summary>
        public LenovoLegionNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Lenovo Legion NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Lenovo") || ProductContains(mainboard, "Lenovo"))
                && ProductContains(mainboard, "Legion");
        }

        #endregion
    }
}
