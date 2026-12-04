// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Foxconn
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Foxconn P31 mainboard.
    /// </summary>
    public sealed class FoxconnP31 : FoxconnIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="FoxconnP31"/> class.
        /// </summary>
        public FoxconnP31()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "P31";

        #endregion
    }
}
