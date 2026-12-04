// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE B760 AORUS ELITE AX DDR4 mainboard.
    /// </summary>
    public sealed class GigabyteB760AorusEliteAxDdr4 : GigabyteNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteB760AorusEliteAxDdr4"/> class.
        /// </summary>
        public GigabyteB760AorusEliteAxDdr4()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateGigabyteNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B760 AORUS ELITE AX DDR4";

        #endregion
    }
}
