// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS CROSSHAIR VIII EXTREME mainboard.
    /// </summary>
    public sealed class AsusRogCrosshairViiiExtreme : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogCrosshairViiiExtreme"/> class.
        /// </summary>
        public AsusRogCrosshairViiiExtreme()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG CROSSHAIR VIII EXTREME";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CROSSHAIR VIII EXTREME";

        #endregion
    }
}
