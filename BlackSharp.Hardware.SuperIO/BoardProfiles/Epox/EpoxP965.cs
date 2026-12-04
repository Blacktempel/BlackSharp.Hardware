// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Epox
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Epox P965 mainboard.
    /// </summary>
    public sealed class EpoxP965 : EpoxWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EpoxP965"/> class.
        /// </summary>
        public EpoxP965()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "P965";

        #endregion
    }
}
