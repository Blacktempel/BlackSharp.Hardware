// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Lenovo
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="Lenovo81CgNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class Lenovo81CgNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Lenovo81CgNct67xxBoardProfile"/> class.
        /// </summary>
        public Lenovo81CgNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateMobileMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Lenovo 81CG NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && ProductContainsAny(mainboard, "Lenovo 81CG", "81CG");
        }

        #endregion
    }
}
