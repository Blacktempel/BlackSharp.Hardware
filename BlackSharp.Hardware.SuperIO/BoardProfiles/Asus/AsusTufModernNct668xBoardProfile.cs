// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusTufModernNct668xBoardProfile"/>.
    /// </summary>
    public sealed class AsusTufModernNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTufModernNct668xBoardProfile"/> class.
        /// </summary>
        public AsusTufModernNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateAsusMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS TUF Modern NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && (ProductContains(mainboard, "TUF")
                 && ProductContainsAny(mainboard, "Z690", "Z790", "Z890", "X670", "X870", "B650", "B850"));
        }

        #endregion
    }
}
