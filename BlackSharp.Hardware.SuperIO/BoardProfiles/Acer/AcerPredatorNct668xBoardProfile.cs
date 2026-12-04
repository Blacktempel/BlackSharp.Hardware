// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Acer
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AcerPredatorNct668xBoardProfile"/>.
    /// </summary>
    public sealed class AcerPredatorNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AcerPredatorNct668xBoardProfile"/> class.
        /// </summary>
        public AcerPredatorNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Acer Predator NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsAcer(mainboard)
                && ProductContainsAny(mainboard, "Predator", "PO5-625s");
        }

        #endregion
    }
}
