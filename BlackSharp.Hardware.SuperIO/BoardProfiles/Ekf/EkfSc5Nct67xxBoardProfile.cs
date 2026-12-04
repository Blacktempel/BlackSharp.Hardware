// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Ekf
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="EkfSc5Nct67xxBoardProfile"/>.
    /// </summary>
    public sealed class EkfSc5Nct67xxBoardProfile : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EkfSc5Nct67xxBoardProfile"/> class.
        /// </summary>
        public EkfSc5Nct67xxBoardProfile()
            : base(NuvotonNct67xxMappings.CreateEkfMappings())
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "EKF SC5 NCT67xx";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonBoardProfileChipSets.Nct67xx.Contains(chip.Identity.Chip)
                && IsEkf(mainboard)
                && ProductContains(mainboard, "SC5");
        }

        #endregion
    }
}
