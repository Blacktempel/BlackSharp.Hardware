// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock H470 Steel mainboard.
    /// </summary>
    public sealed class AsrockH470Steel : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockH470Steel"/> class.
        /// </summary>
        public AsrockH470Steel()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateAsrockNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "H470 Steel";

        #endregion
    }
}
