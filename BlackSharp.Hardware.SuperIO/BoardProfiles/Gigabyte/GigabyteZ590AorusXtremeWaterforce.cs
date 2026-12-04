// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE Z590 AORUS XTREME WATERFORCE mainboard.
    /// </summary>
    public sealed class GigabyteZ590AorusXtremeWaterforce : GigabyteNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteZ590AorusXtremeWaterforce"/> class.
        /// </summary>
        public GigabyteZ590AorusXtremeWaterforce()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateGigabyteWaterforceNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z590 AORUS XTREME WATERFORCE";

        #endregion
    }
}
