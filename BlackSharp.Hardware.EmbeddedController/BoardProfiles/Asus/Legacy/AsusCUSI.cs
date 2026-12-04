// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.BoardProfiles.Asus.Legacy
{
    /// <summary>
    /// Defines the embedded-controller sensor profile for the ASUS CUSI mainboard.
    /// </summary>
    public sealed class AsusCUSI : AsusAs99127ExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusCUSI"/> class.
        /// </summary>
        public AsusCUSI()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CUSI";

        #endregion
    }
}
