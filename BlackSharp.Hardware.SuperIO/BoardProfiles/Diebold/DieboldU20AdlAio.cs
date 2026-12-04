// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Diebold
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Diebold U2.0-ADL-AIO mainboard.
    /// </summary>
    public sealed class DieboldU20AdlAio : DieboldNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DieboldU20AdlAio"/> class.
        /// </summary>
        public DieboldU20AdlAio()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateDesktopNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "U2.0-ADL-AIO";

        #endregion
    }
}
