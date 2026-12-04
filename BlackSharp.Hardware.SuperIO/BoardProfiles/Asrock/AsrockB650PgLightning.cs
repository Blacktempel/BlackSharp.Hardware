// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock B650 PG Lightning mainboard.
    /// </summary>
    public sealed class AsrockB650PgLightning : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockB650PgLightning"/> class.
        /// </summary>
        public AsrockB650PgLightning()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateAsrockNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B650 PG Lightning";

        #endregion
    }
}
