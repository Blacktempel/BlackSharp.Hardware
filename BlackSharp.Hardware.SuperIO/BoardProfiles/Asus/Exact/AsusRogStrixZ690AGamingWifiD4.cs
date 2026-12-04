// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS STRIX Z690-A GAMING WIFI D4 mainboard.
    /// </summary>
    public sealed class AsusRogStrixZ690AGamingWifiD4 : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogStrixZ690AGamingWifiD4"/> class.
        /// </summary>
        public AsusRogStrixZ690AGamingWifiD4()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ROG STRIX Z690-A GAMING WIFI D4";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"STRIX Z690-A GAMING WIFI D4";

        #endregion
    }
}
