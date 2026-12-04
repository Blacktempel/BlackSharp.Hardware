// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Huawei
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="HuaweiDesktopNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class HuaweiDesktopNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HuaweiDesktopNct67xxBoardProfile"/> class.
        /// </summary>
        public HuaweiDesktopNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Huawei Desktop NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Huawei") || ProductContains(mainboard, "Huawei"))
                && ProductContainsAny(mainboard, "MateStation", "HUAWEI");
        }

        #endregion
    }
}
