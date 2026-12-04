// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock AB350 Gaming K4 mainboard.
    /// </summary>
    public sealed class AsrockAB350GamingK4 : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockAB350GamingK4"/> class.
        /// </summary>
        public AsrockAB350GamingK4()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "AB350 Gaming K4";

        #endregion
    }
}
