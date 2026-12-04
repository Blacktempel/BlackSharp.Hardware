// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiNct6795DBoardProfile"/>.
    /// </summary>
    public sealed class MsiNct6795DBoardProfile : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiNct6795DBoardProfile"/> class.
        /// </summary>
        public MsiNct6795DBoardProfile()
            : base
            (
                new("NCT6795D.FAN1", "Fan #1"),
                new("NCT6795D.FAN2", "Fan #2"),
                new("NCT6795D.FAN3", "Fan #3"),
                new("NCT6795D.FAN4", "Fan #4"),
                new("NCT6795D.FAN5", "Fan #5"),
                new("NCT6795D.FAN6", "Fan #6"),
                new("NCT6795D.FAN7", "Fan #7")
            )
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI NCT6795D";

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.ChipFallback;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsNct679xChip(chip) && IsMsi(mainboard);
        }

        #endregion
    }
}
