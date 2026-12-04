// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Timi
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="TimiRedmiBookNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class TimiRedmiBookNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="TimiRedmiBookNct67xxBoardProfile"/> class.
        /// </summary>
        public TimiRedmiBookNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateMobileMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "TIMI RedmiBook NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (Contains(mainboard.Manufacturer, "TIMI") || ProductContains(mainboard, "TIMI") || ProductContains(mainboard, "RedmiBook"))
                && ProductContainsAny(mainboard, "RedmiBook", "TIMI");
        }

        #endregion
    }
}
