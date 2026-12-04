// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Evga
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Evga 140-SS-E177 mainboard.
    /// </summary>
    public sealed class Evga140SsE177 : EvgaWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Evga140SsE177"/> class.
        /// </summary>
        public Evga140SsE177()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "140-SS-E177";

        #endregion
    }
}
