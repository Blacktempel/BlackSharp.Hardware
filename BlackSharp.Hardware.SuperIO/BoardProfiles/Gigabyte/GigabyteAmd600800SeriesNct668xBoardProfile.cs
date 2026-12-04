// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Provides the GIGABYTE AMD 600/800-series NCT668x board profile used by the hardware monitoring system.
    /// </summary>
    public sealed class GigabyteAmd600800SeriesNct668xBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteAmd600800SeriesNct668xBoardProfile"/> class.
        /// </summary>
        public GigabyteAmd600800SeriesNct668xBoardProfile()
            : base(NuvotonNct668xMappings.CreateGigabyteMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "GIGABYTE AMD 600/800 Series NCT668x";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct668x.Contains(chip.Identity.Chip)
                && IsGigabyte(mainboard)
                && ProductContainsAny(mainboard, "X670", "X870", "B650", "B850");
        }

        #endregion
    }
}
