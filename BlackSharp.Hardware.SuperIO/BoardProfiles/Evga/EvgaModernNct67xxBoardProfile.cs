// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Evga
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="EvgaModernNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class EvgaModernNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EvgaModernNct67xxBoardProfile"/> class.
        /// </summary>
        public EvgaModernNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateDesktopMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "EVGA modern NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsEvga(mainboard)
                && ProductContainsAny(mainboard, "Z170", "Z270", "Z370", "Z390", "Z490", "Z590", "Z690", "Z790");
        }

        #endregion
    }
}
