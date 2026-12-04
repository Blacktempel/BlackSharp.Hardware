// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Legacy
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock Z77 Extreme11 mainboard.
    /// </summary>
    public sealed class AsrockZ77Extreme11 : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockZ77Extreme11"/> class.
        /// </summary>
        public AsrockZ77Extreme11()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z77 Extreme11";

        #endregion
    }
}
