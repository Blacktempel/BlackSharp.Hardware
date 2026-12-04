// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiAmd400SeriesNct679xBoardProfile"/>.
    /// </summary>
    public sealed class MsiAmd400SeriesNct679xBoardProfile : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiAmd400SeriesNct679xBoardProfile"/> class.
        /// </summary>
        public MsiAmd400SeriesNct679xBoardProfile()
            : base(MsiNct6795DMappings.CreateB450StandardFanOrderMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI AMD 400 Series NCT679x";

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.ProductFamily;

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsMsi(mainboard)
                && IsNct679xChip(chip)
                && ProductContainsAny(mainboard, "X470", "B450", "MS-7C02", "7C02");
        }

        #endregion
    }
}
