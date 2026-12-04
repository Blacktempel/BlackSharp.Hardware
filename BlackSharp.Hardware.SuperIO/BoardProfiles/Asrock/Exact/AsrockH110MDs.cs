// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock H110M-DS mainboard.
    /// </summary>
    public sealed class AsrockH110MDs : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockH110MDs"/> class.
        /// </summary>
        public AsrockH110MDs()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "H110M-DS";

        #endregion
    }
}
