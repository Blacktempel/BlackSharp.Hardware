// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Provides the Intel 6-series desktop-board NCT67xx profile used by the hardware monitoring system.
    /// </summary>
    public sealed class IntelDesktopBoardSixSeriesNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDesktopBoardSixSeriesNct67xxBoardProfile"/> class.
        /// </summary>
        public IntelDesktopBoardSixSeriesNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateIntelDesktopBoardMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Intel 6 Series Desktop Board NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Intel")
                 || ProductContains(mainboard, "Intel"))
                && ProductContainsAny(mainboard, "DP67", "DH67", "DH61", "DB65", "DQ67", "DZ68");
        }

        #endregion
    }
}
