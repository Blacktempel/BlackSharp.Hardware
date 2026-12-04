// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS CROSSHAIR VIII IMPACT mainboard.
    /// </summary>
    public sealed class AsusRogCrosshairViiiImpact : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogCrosshairViiiImpact"/> class.
        /// </summary>
        public AsusRogCrosshairViiiImpact()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG CROSSHAIR VIII IMPACT";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CROSSHAIR VIII IMPACT";

        #endregion
    }
}
