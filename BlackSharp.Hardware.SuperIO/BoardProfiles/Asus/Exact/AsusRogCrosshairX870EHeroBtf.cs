// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS CROSSHAIR X870E HERO BTF mainboard.
    /// </summary>
    public sealed class AsusRogCrosshairX870EHeroBtf : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogCrosshairX870EHeroBtf"/> class.
        /// </summary>
        public AsusRogCrosshairX870EHeroBtf()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG CROSSHAIR X870E HERO BTF";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CROSSHAIR X870E HERO BTF";

        #endregion
    }
}
