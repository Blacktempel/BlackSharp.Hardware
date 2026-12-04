// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Jetway
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Jetway JNF mainboard.
    /// </summary>
    public sealed class JetwayJnf : JetwayWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JetwayJnf"/> class.
        /// </summary>
        public JetwayJnf()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "JNF";

        #endregion
    }
}
