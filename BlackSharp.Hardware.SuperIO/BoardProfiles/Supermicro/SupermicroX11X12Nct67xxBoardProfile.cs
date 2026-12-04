// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Supermicro
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="SupermicroX11X12Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class SupermicroX11X12Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SupermicroX11X12Nct67xxBoardProfile"/> class.
        /// </summary>
        public SupermicroX11X12Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateSupermicroMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Supermicro X11/X12 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsSupermicro(mainboard)
                && ProductContainsAny(mainboard, "X11", "X12");
        }

        #endregion
    }
}
