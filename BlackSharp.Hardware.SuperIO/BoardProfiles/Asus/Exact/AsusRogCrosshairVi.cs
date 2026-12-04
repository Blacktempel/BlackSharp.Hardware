// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS CROSSHAIR VI mainboard.
    /// </summary>
    public sealed class AsusRogCrosshairVi : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogCrosshairVi"/> class.
        /// </summary>
        public AsusRogCrosshairVi()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateCrosshairViMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "CROSSHAIR VI";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CROSSHAIR VI ";

        #endregion
    }
}
