// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Foxconn
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Foxconn P43 mainboard.
    /// </summary>
    public sealed class FoxconnP43 : FoxconnIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="FoxconnP43"/> class.
        /// </summary>
        public FoxconnP43()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "P43";

        #endregion
    }
}
