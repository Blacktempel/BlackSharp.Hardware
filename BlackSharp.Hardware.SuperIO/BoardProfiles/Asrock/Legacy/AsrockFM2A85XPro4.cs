// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Legacy
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock FM2A85X Pro4 mainboard.
    /// </summary>
    public sealed class AsrockFM2A85XPro4 : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockFM2A85XPro4"/> class.
        /// </summary>
        public AsrockFM2A85XPro4()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "FM2A85X Pro4";

        #endregion
    }
}
