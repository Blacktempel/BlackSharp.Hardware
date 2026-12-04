// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Legacy
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock Z87E-ITX mainboard.
    /// </summary>
    public sealed class AsrockZ87EITX : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockZ87EITX"/> class.
        /// </summary>
        public AsrockZ87EITX()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z87E-ITX";

        #endregion
    }
}
