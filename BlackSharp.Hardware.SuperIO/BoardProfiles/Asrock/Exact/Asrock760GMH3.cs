// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock 760GMH3 mainboard.
    /// </summary>
    public sealed class Asrock760GMH3 : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Asrock760GMH3"/> class.
        /// </summary>
        public Asrock760GMH3()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateAsrockNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "760GMH3";

        #endregion
    }
}
