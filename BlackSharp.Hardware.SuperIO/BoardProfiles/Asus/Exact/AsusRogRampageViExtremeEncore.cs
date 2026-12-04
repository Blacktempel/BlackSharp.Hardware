// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS RAMPAGE VI EXTREME ENCORE mainboard.
    /// </summary>
    public sealed class AsusRogRampageViExtremeEncore : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogRampageViExtremeEncore"/> class.
        /// </summary>
        public AsusRogRampageViExtremeEncore()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ROG RAMPAGE VI EXTREME ENCORE";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"RAMPAGE VI EXTREME ENCORE";

        #endregion
    }
}
