// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock Z690 Steel Legend Wi-Fi 6E/D5 mainboard.
    /// </summary>
    public sealed class AsrockZ690SteelLegendWifi6ED5 : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockZ690SteelLegendWifi6ED5"/> class.
        /// </summary>
        public AsrockZ690SteelLegendWifi6ED5()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct668x, NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z690 Steel Legend WiFi 6E/D5";

        #endregion
    }
}
