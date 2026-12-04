// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE G41M-ES2H mainboard.
    /// </summary>
    public sealed class GigabyteG41MES2H : GigabyteNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteG41MES2H"/> class.
        /// </summary>
        public GigabyteG41MES2H()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateGigabyteNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "G41M-ES2H";

        #endregion
    }
}
