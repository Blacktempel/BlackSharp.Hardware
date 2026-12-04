// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE Z890 AORUS ELITE PLUS mainboard.
    /// </summary>
    public sealed class GigabyteZ890AorusElitePlus : GigabyteNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteZ890AorusElitePlus"/> class.
        /// </summary>
        public GigabyteZ890AorusElitePlus()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateGigabyteNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z890 AORUS ELITE PLUS";

        #endregion
    }
}
