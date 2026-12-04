// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock H170 Performance mainboard.
    /// </summary>
    public sealed class AsrockH170Performance : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockH170Performance"/> class.
        /// </summary>
        public AsrockH170Performance()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "H170 Performance";

        #endregion
    }
}
