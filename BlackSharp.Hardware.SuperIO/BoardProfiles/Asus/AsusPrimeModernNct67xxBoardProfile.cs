// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusPrimeModernNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class AsusPrimeModernNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusPrimeModernNct67xxBoardProfile"/> class.
        /// </summary>
        public AsusPrimeModernNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateAsusMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS PRIME Modern NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && (ProductContains(mainboard, "PRIME")
                 && ProductContainsAny(mainboard, "Z690", "Z790", "Z890", "X670", "X870", "B650", "B850"));
        }

        #endregion
    }
}
