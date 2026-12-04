// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Maxsun B850M WIFI mainboard.
    /// </summary>
    public sealed class MaxsunB850MWifi : MaxsunNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MaxsunB850MWifi"/> class.
        /// </summary>
        public MaxsunB850MWifi()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B850M WIFI";

        #endregion
    }
}
