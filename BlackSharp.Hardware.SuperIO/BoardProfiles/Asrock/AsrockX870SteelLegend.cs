// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock X870 Steel Legend mainboard.
    /// </summary>
    public sealed class AsrockX870SteelLegend : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockX870SteelLegend"/> class.
        /// </summary>
        public AsrockX870SteelLegend()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct668x, NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "X870 Steel Legend";

        #endregion
    }
}
