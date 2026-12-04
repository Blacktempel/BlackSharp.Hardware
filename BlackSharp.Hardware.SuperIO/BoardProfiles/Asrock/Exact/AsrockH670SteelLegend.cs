// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock H670 Steel Legend mainboard.
    /// </summary>
    public sealed class AsrockH670SteelLegend : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockH670SteelLegend"/> class.
        /// </summary>
        public AsrockH670SteelLegend()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct668x, NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "H670 Steel Legend";

        #endregion
    }
}
