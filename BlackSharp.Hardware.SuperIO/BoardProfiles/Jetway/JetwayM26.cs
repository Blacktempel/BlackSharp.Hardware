// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Jetway
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Jetway M26 mainboard.
    /// </summary>
    public sealed class JetwayM26 : JetwayWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JetwayM26"/> class.
        /// </summary>
        public JetwayM26()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "M26";

        #endregion
    }
}
