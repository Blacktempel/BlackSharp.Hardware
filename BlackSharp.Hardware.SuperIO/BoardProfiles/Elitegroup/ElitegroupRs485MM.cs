// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Elitegroup
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Elitegroup RS485M-M mainboard.
    /// </summary>
    public sealed class ElitegroupRs485MM : ElitegroupIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ElitegroupRs485MM"/> class.
        /// </summary>
        public ElitegroupRs485MM()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "RS485M-M";

        #endregion
    }
}
