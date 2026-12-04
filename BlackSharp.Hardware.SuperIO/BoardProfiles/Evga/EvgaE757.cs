// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Evga
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Evga E757 mainboard.
    /// </summary>
    public sealed class EvgaE757 : EvgaWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EvgaE757"/> class.
        /// </summary>
        public EvgaE757()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "E757";

        #endregion
    }
}
