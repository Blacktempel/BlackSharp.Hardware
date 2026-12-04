// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiIntel300SeriesNct679xBoardProfile"/>.
    /// </summary>
    public sealed class MsiIntel300SeriesNct679xBoardProfile : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiIntel300SeriesNct679xBoardProfile"/> class.
        /// </summary>
        public MsiIntel300SeriesNct679xBoardProfile()
            : base(MsiNct6795DMappings.CreateIntel300CpuSocketAndCoreMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI Intel 300 Series NCT679x";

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
                && ProductContainsAny(mainboard, "Z390", "H370", "H310", "B360");
        }

        #endregion
    }
}
