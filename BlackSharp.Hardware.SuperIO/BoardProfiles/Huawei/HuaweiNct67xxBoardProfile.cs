// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Huawei
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="HuaweiNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class HuaweiNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HuaweiNct67xxBoardProfile"/> class.
        /// </summary>
        public HuaweiNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateMobileMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Huawei NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "Huawei") || ProductContains(mainboard, "Huawei"));
        }

        #endregion
    }
}
