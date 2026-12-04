// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Lenovo.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for Lenovo desktop systems using the MAHOBAY mainboard.
    /// </summary>
    public sealed class LenovoMahobay : LenovoNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LenovoMahobay"/> class.
        /// </summary>
        public LenovoMahobay()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateDesktopNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "MAHOBAY";

        #endregion
    }
}
