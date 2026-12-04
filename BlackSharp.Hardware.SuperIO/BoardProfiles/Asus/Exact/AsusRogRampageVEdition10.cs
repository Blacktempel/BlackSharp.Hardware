// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS RAMPAGE V EDITION 10 mainboard.
    /// </summary>
    public sealed class AsusRogRampageVEdition10 : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogRampageVEdition10"/> class.
        /// </summary>
        public AsusRogRampageVEdition10()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ROG RAMPAGE V EDITION 10";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"RAMPAGE V EDITION 10";

        #endregion
    }
}
