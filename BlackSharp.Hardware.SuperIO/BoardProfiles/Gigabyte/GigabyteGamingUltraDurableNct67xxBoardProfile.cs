// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Provides the GIGABYTE Gaming/Ultra Durable NCT67xx board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class GigabyteGamingUltraDurableNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteGamingUltraDurableNct67xxBoardProfile"/> class.
        /// </summary>
        public GigabyteGamingUltraDurableNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateGigabyteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "GIGABYTE Gaming/Ultra Durable NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsGigabyte(mainboard)
                && ProductContainsAny(mainboard, "Gaming", "UD", "D3H", "DS3H", "Ultra Durable");
        }

        #endregion
    }
}
