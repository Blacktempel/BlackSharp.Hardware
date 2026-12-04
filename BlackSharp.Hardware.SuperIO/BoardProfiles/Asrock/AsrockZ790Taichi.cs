// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock Z790 Taichi mainboard.
    /// </summary>
    public sealed class AsrockZ790Taichi : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockZ790Taichi"/> class.
        /// </summary>
        public AsrockZ790Taichi()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct668x, NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z790 Taichi";

        #endregion
    }
}
