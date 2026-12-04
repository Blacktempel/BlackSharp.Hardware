// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.BoardProfiles.Asus.Legacy
{
    /// <summary>
    /// Defines the embedded-controller sensor profile for the ASUS TUSL2 mainboard.
    /// </summary>
    public sealed class AsusTUSL2 : AsusAs99127ExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTUSL2"/> class.
        /// </summary>
        public AsusTUSL2()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "TUSL2";

        #endregion
    }
}
