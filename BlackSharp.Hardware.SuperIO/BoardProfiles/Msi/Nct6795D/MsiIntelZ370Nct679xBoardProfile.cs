// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiIntelZ370Nct679xBoardProfile"/>.
    /// </summary>
    public sealed class MsiIntelZ370Nct679xBoardProfile : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiIntelZ370Nct679xBoardProfile"/> class.
        /// </summary>
        public MsiIntelZ370Nct679xBoardProfile()
            : base(MsiNct6795DMappings.CreateZ370StandardFanOrderMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI Intel Z370 NCT679x";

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
                && ProductContains(mainboard, "Z370");
        }

        #endregion
    }
}
