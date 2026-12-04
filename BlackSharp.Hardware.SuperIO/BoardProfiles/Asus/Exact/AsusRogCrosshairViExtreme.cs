// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS CROSSHAIR VI EXTREME mainboard.
    /// </summary>
    public sealed class AsusRogCrosshairViExtreme : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogCrosshairViExtreme"/> class.
        /// </summary>
        public AsusRogCrosshairViExtreme()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateCrosshairViExtremeMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG CROSSHAIR VI EXTREME";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CROSSHAIR VI EXTREME";

        #endregion
    }
}
