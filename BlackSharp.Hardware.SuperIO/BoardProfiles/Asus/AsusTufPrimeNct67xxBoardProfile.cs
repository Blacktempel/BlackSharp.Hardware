// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusTufPrimeNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class AsusTufPrimeNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTufPrimeNct67xxBoardProfile"/> class.
        /// </summary>
        public AsusTufPrimeNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsusMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS TUF/PRIME NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "TUF GAMING X570",
                    "TUF GAMING B550",
                    "TUF GAMING X670E",
                    "TUF GAMING X870",
                    "PRIME X570",
                    "PRIME B550",
                    "PRIME X670",
                    "PRIME X870");
        }

        #endregion
    }
}
