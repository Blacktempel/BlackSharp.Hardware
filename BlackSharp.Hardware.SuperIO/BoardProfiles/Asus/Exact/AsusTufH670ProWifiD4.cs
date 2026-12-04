// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS TUF GAMING H670-PRO WIFI D4 mainboard.
    /// </summary>
    public sealed class AsusTufH670ProWifiD4 : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTufH670ProWifiD4"/> class.
        /// </summary>
        public AsusTufH670ProWifiD4()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"TUF GAMING H670-PRO WIFI D4";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"TUF GAMING H670-PRO WIFI D4";

        #endregion
    }
}
