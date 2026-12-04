// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Evga
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Evga E756 mainboard.
    /// </summary>
    public sealed class EvgaE756 : EvgaWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EvgaE756"/> class.
        /// </summary>
        public EvgaE756()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "E756";

        #endregion
    }
}
