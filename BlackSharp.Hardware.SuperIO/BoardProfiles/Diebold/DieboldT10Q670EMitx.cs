// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Diebold
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Diebold T1.0-Q670E-mITX mainboard.
    /// </summary>
    public sealed class DieboldT10Q670EMitx : DieboldNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DieboldT10Q670EMitx"/> class.
        /// </summary>
        public DieboldT10Q670EMitx()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateDesktopNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "T1.0-Q670E-mITX";

        #endregion
    }
}
