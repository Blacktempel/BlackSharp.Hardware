// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Diebold
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Diebold R1.0-Q370-uATX mainboard.
    /// </summary>
    public sealed class DieboldR10Q370Uatx : DieboldNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DieboldR10Q370Uatx"/> class.
        /// </summary>
        public DieboldR10Q370Uatx()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateDesktopNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "R1.0-Q370-uATX";

        #endregion
    }
}
