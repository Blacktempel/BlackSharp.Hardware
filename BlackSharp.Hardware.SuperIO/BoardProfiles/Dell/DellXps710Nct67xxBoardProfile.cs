// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dell
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="DellXps710Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class DellXps710Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DellXps710Nct67xxBoardProfile"/> class.
        /// </summary>
        public DellXps710Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateServerMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Dell XPS 710 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (ProductContains(mainboard, "Dell XPS 710") || (Contains(mainboard.Manufacturer, "Dell") && ProductContains(mainboard, "XPS 710")));
        }

        #endregion
    }
}
