// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Evga
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Evga SR-2 mainboard.
    /// </summary>
    public sealed class EvgaSr2 : EvgaWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EvgaSr2"/> class.
        /// </summary>
        public EvgaSr2()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "SR-2";

        #endregion
    }
}
