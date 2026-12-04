// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE Z890 AORUS TACHYON ICE mainboard.
    /// </summary>
    public sealed class GigabyteZ890AorusTachyonIce : GigabyteNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteZ890AorusTachyonIce"/> class.
        /// </summary>
        public GigabyteZ890AorusTachyonIce()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateGigabyteNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z890 AORUS TACHYON ICE";

        #endregion
    }
}
