// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Maxsun Z890M GKD5 mainboard.
    /// </summary>
    public sealed class MaxsunZ890MGkd5 : MaxsunNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MaxsunZ890MGkd5"/> class.
        /// </summary>
        public MaxsunZ890MGkd5()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z890M GKD5";

        #endregion
    }
}
