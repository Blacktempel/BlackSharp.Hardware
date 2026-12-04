// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS RAMPAGE IV BLACK EDITION mainboard.
    /// </summary>
    public sealed class AsusRogRampageIvBlackEdition : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogRampageIvBlackEdition"/> class.
        /// </summary>
        public AsusRogRampageIvBlackEdition()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ROG RAMPAGE IV BLACK EDITION";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"RAMPAGE IV BLACK EDITION";

        #endregion
    }
}
