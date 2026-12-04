// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Provides the Intel 7-series desktop-board NCT67xx profile used by the hardware monitoring system.
    /// </summary>
    public sealed class IntelDesktopBoardSevenSeriesNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDesktopBoardSevenSeriesNct67xxBoardProfile"/> class.
        /// </summary>
        public IntelDesktopBoardSevenSeriesNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateIntelDesktopBoardMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Intel 7 Series Desktop Board NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Intel")
                 || ProductContains(mainboard, "Intel"))
                && ProductContainsAny(mainboard, "DZ77", "B75", "H77", "DQ77");
        }

        #endregion
    }
}
