// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Hp
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the HP Z800 Workstation mainboard with product code 0AECh.
    /// </summary>
    public sealed class HpZ800Workstation : HpNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HpZ800Workstation"/> class.
        /// </summary>
        public HpZ800Workstation()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateServerMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "0AECh";

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "HP Z800 Workstation";

        #endregion
    }
}
