// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.BoardProfiles.Asus.Legacy
{
    /// <summary>
    /// Defines the embedded-controller sensor profile for the ASUS CUSL2 mainboard.
    /// </summary>
    public sealed class AsusCUSL2 : AsusAs99127ExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusCUSL2"/> class.
        /// </summary>
        public AsusCUSL2()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CUSL2";

        #endregion
    }
}
