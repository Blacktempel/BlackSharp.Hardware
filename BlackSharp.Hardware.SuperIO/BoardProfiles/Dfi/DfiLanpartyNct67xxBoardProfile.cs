// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="DfiLanpartyNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class DfiLanpartyNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DfiLanpartyNct67xxBoardProfile"/> class.
        /// </summary>
        public DfiLanpartyNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateServerMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "DFI LANPARTY NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (IsDfiLanparty(mainboard));
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether dfi lanparty.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsDfiLanparty(MainboardIdentity mainboard)
        {
            return Contains(mainboard.Manufacturer, "DFI")
                && ProductContainsAny(mainboard, "LANPARTY", "LP", "Infinity");
        }

        #endregion
    }
}
