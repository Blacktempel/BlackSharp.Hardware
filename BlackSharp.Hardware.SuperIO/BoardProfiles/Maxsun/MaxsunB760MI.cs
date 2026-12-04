// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Maxsun B760M I mainboard.
    /// </summary>
    public sealed class MaxsunB760MI : MaxsunNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MaxsunB760MI"/> class.
        /// </summary>
        public MaxsunB760MI()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B760M I";

        #endregion
    }
}
