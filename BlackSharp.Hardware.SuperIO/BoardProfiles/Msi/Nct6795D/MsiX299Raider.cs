// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiX299Raider"/>.
    /// </summary>
    public sealed class MsiX299Raider : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX299Raider"/> class.
        /// </summary>
        public MsiX299Raider()
            : base(MsiNct6795DMappings.CreateX299RaiderMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI X299 RAIDER";

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsNct679xChip(chip)
                && IsMsi(mainboard)
                && ProductContainsAny(mainboard, "X299 RAIDER", "MS-7A94");
        }

        #endregion
    }
}
