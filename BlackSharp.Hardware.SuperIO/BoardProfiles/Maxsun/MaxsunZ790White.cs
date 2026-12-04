// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Maxsun Z790 White mainboard.
    /// </summary>
    public sealed class MaxsunZ790White : MaxsunNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MaxsunZ790White"/> class.
        /// </summary>
        public MaxsunZ790White()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z790 White";

        #endregion
    }
}
