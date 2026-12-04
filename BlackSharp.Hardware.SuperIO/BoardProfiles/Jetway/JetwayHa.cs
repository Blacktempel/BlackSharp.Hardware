// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Jetway
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Jetway HA mainboard.
    /// </summary>
    public sealed class JetwayHa : JetwayWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JetwayHa"/> class.
        /// </summary>
        public JetwayHa()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "HA";

        #endregion
    }
}
