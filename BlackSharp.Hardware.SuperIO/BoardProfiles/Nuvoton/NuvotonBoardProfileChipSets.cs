// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="NuvotonBoardProfileChipSets"/>.
    /// </summary>
    static class NuvotonBoardProfileChipSets
    {
        #region Fields

        /// <summary>
        /// Stores the known NCT67xx entries used by this component.
        /// </summary>
        public static readonly MainboardChipModel[] Nct67xx =
        {
            MainboardChipModel.NuvotonNCT6776F,
            MainboardChipModel.NuvotonNCT6779D,
            MainboardChipModel.NuvotonNCT6791D,
            MainboardChipModel.NuvotonNCT6792D,
            MainboardChipModel.NuvotonNCT6792DA,
            MainboardChipModel.NuvotonNCT67xx,
            MainboardChipModel.NuvotonNCT6793D,
            MainboardChipModel.NuvotonNCT6795D,
            MainboardChipModel.NuvotonNCT6796D,
            MainboardChipModel.NuvotonNCT6796DR,
            MainboardChipModel.NuvotonNCT6796DS,
            MainboardChipModel.NuvotonNCT6797D,
            MainboardChipModel.NuvotonNCT6798D,
            MainboardChipModel.NuvotonNCT6799D,
            MainboardChipModel.NuvotonNCT5584D,
            MainboardChipModel.NuvotonNCT5585D,
            MainboardChipModel.NuvotonNCT6701D,
        };

        /// <summary>
        /// Stores the known NCT668x entries used by this component.
        /// </summary>
        public static readonly MainboardChipModel[] Nct668x =
        {
            MainboardChipModel.NuvotonNCT6681D,
            MainboardChipModel.NuvotonNCT6683DT,
            MainboardChipModel.NuvotonNCT6685D,
            MainboardChipModel.NuvotonNCT6686D,
            MainboardChipModel.NuvotonNCT6686A,
            MainboardChipModel.NuvotonNCT6687D,
            MainboardChipModel.NuvotonNCT6687DR,
            MainboardChipModel.NuvotonNCT5887D,
        };

        #endregion
    }
}
