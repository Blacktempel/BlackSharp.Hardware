// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Jetway
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Jetway PA78 mainboard.
    /// </summary>
    public sealed class JetwayPa78 : JetwayWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JetwayPa78"/> class.
        /// </summary>
        public JetwayPa78()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "PA78";

        #endregion
    }
}
