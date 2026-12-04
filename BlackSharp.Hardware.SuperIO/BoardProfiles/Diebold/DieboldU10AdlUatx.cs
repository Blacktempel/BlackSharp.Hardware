// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Diebold
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Diebold U1.0-ADL-uATX mainboard.
    /// </summary>
    public sealed class DieboldU10AdlUatx : DieboldNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DieboldU10AdlUatx"/> class.
        /// </summary>
        public DieboldU10AdlUatx()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateDesktopNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "U1.0-ADL-uATX";

        #endregion
    }
}
