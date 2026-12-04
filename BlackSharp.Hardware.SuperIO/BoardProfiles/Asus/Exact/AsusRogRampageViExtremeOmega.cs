// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS RAMPAGE VI EXTREME OMEGA mainboard.
    /// </summary>
    public sealed class AsusRogRampageViExtremeOmega : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogRampageViExtremeOmega"/> class.
        /// </summary>
        public AsusRogRampageViExtremeOmega()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ROG RAMPAGE VI EXTREME OMEGA";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"RAMPAGE VI EXTREME OMEGA";

        #endregion
    }
}
