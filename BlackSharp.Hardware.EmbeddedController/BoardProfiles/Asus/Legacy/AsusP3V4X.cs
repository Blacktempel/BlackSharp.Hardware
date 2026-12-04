// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.BoardProfiles.Asus.Legacy
{
    /// <summary>
    /// Defines the embedded-controller sensor profile for the ASUS P3V4X mainboard.
    /// </summary>
    public sealed class AsusP3V4X : AsusAs99127ExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusP3V4X"/> class.
        /// </summary>
        public AsusP3V4X()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "P3V4X";

        #endregion
    }
}
