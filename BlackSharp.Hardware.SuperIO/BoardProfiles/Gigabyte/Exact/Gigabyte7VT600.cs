// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE 7VT600 mainboard.
    /// </summary>
    public sealed class Gigabyte7VT600 : GigabyteNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Gigabyte7VT600"/> class.
        /// </summary>
        public Gigabyte7VT600()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateGigabyteNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "7VT600";

        #endregion
    }
}
