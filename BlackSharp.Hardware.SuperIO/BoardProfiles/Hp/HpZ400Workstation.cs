// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Hp
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the HP Z400 Workstation mainboard with product code 0B4Ch.
    /// </summary>
    public sealed class HpZ400Workstation : HpNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HpZ400Workstation"/> class.
        /// </summary>
        public HpZ400Workstation()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateServerMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "0B4Ch";

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "HP Z400 Workstation";

        #endregion
    }
}
