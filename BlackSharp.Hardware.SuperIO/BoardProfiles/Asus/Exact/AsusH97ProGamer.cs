// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS H97-PRO GAMER mainboard.
    /// </summary>
    public sealed class AsusH97ProGamer : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusH97ProGamer"/> class.
        /// </summary>
        public AsusH97ProGamer()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"H97-PRO GAMER";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"H97-PRO GAMER";

        #endregion
    }
}
