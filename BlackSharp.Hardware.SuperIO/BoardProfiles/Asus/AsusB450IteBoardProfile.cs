// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="AsusB450IteBoardProfile"/>.
    /// </summary>
    public sealed class AsusB450IteBoardProfile : LegacyBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusB450IteBoardProfile"/> class.
        /// </summary>
        public AsusB450IteBoardProfile()
            : base(AsusIteMappings.CreateAmd300400MainstreamMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS B450 ITE";

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.ProductFamily;

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsAsus(mainboard)
                && IsSupportedChip(chip)
                && ProductContains(mainboard, "B450");
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether supported chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedChip(MainboardChipDevice chip)
        {
            return chip.Identity.Chip == MainboardChipModel.IteIT8655E
                || chip.Identity.Chip == MainboardChipModel.IteIT8665E;
        }

        #endregion
    }
}
