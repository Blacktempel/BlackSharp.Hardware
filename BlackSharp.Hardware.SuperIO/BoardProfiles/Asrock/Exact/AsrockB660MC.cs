// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock B660M-C mainboard.
    /// </summary>
    public sealed class AsrockB660MC : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockB660MC"/> class.
        /// </summary>
        public AsrockB660MC()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct668x, NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B660M-C";

        #endregion
    }
}
