// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Intel
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="IntelDesktopBoardWinbondBoardProfile"/>.
    /// </summary>
    public sealed class IntelDesktopBoardWinbondBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelDesktopBoardWinbondBoardProfile"/> class.
        /// </summary>
        public IntelDesktopBoardWinbondBoardProfile()
            : base(LegacyBoardProfileMappings.CreateIntelWinbondMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Intel Desktop Board Winbond";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsWinbondChip(chip)
                && IsIntel(mainboard)
                && ProductContainsAny(
                    mainboard,
                    "D5400XS",
                    "D955XBK",
                    "D975XBX",
                    "DX38BT",
                    "DX48BT",
                    "DX58SO",
                    "DP55KG",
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
                    "DQ77");
        }

        #endregion
    }
}
