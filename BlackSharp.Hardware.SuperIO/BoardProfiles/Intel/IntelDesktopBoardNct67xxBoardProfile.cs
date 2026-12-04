// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="IntelDesktopBoardNct67xxBoardProfile"/>.
    /// </summary>
    public sealed class IntelDesktopBoardNct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDesktopBoardNct67xxBoardProfile"/> class.
        /// </summary>
        public IntelDesktopBoardNct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateIntelDesktopBoardMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Intel Desktop Board NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && (IsIntelDesktopBoard(mainboard));
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether Intel desktop board.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIntelDesktopBoard(MainboardIdentity mainboard)
        {
            return Contains(mainboard.Manufacturer, "Intel")
                && ProductContainsAny(
                    mainboard,
                    "D955XBK",
                    "D975XBX",
                    "DX38BT",
                    "DX48BT",
                    "DX58SO",
                    "DP67",
                    "DH67",
                    "DH61",
                    "DB65",
                    "DQ67",
                    "DZ68",
                    "DZ77",
                    "DZ75",
                    "DH77",
                    "DB75",
                    "DQ77",
                    "D5400XS");
        }

        #endregion
    }
}
