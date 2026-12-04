// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE EX58-UD4P mainboard.
    /// </summary>
    public sealed class GigabyteEX58UD4P : GigabyteNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteEX58UD4P"/> class.
        /// </summary>
        public GigabyteEX58UD4P()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateGigabyteNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "EX58-UD4P";

        #endregion
    }
}
