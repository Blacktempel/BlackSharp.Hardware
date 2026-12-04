// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock B250M Pro4 mainboard.
    /// </summary>
    public sealed class AsrockB250MPro4 : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockB250MPro4"/> class.
        /// </summary>
        public AsrockB250MPro4()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B250M Pro4";

        #endregion
    }
}
