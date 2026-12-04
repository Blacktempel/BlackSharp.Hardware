// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Maxsun Challenger B860M 2.5G mainboard.
    /// </summary>
    public sealed class MaxsunChallengerB860M25G : MaxsunNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MaxsunChallengerB860M25G"/> class.
        /// </summary>
        public MaxsunChallengerB860M25G()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Challenger B860M 2.5G";

        #endregion
    }
}
