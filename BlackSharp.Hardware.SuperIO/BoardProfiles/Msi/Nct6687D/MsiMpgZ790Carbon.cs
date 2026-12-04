// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiMpgZ790Carbon"/>.
    /// </summary>
    public sealed class MsiMpgZ790Carbon : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ790Carbon"/> class.
        /// </summary>
        public MsiMpgZ790Carbon()
            : base(MsiNct6687DMappings.CreateIntel700MainstreamMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI MPG Z790 CARBON NCT6687D";

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsChip(chip, MainboardChipModel.NuvotonNCT6687D)
                && IsMsi(mainboard)
                && ProductContainsAny(mainboard, "MPG Z790 CARBON MAX", "MPG Z790 CARBON WIFI II");
        }

        #endregion

    }
}
