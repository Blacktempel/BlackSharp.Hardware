// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiNct6687DBoardProfile"/>.
    /// </summary>
    public sealed class MsiNct6687DBoardProfile : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiNct6687DBoardProfile"/> class.
        /// </summary>
        public MsiNct6687DBoardProfile()
            : base(MsiNct6687DMappings.CreateGenericMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI NCT6687D";

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.ChipFallback;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return (IsChip(chip, MainboardChipModel.NuvotonNCT6687D) || IsChip(chip, MainboardChipModel.NuvotonNCT6687DR)) && IsMsi(mainboard);
        }

        #endregion
    }
}
