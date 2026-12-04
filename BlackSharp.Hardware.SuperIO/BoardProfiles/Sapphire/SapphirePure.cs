// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Sapphire PURE mainboard.
    /// </summary>
    public sealed class SapphirePure : SapphireWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SapphirePure"/> class.
        /// </summary>
        public SapphirePure()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "PURE";

        #endregion
    }
}
