// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Provides the GIGABYTE DESIGNARE/AERO NCT67xx board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class GigabyteDesignareAeroNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteDesignareAeroNct67xxBoardProfile"/> class.
        /// </summary>
        public GigabyteDesignareAeroNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateGigabyteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "GIGABYTE DESIGNARE/AERO NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsGigabyte(mainboard)
                && ProductContainsAny(mainboard, "DESIGNARE", "AERO", "TACHYON", "UD");
        }

        #endregion
    }
}
