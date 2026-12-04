// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock B760M Steel mainboard.
    /// </summary>
    public sealed class AsrockB760MSteel : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockB760MSteel"/> class.
        /// </summary>
        public AsrockB760MSteel()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct668x, NuvotonNct668xMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B760M Steel";

        #endregion
    }
}
