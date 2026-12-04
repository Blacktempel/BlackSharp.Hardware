// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS ZENITH EXTREME ALPHA mainboard.
    /// </summary>
    public sealed class AsusRogZenithExtremeAlpha : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogZenithExtremeAlpha"/> class.
        /// </summary>
        public AsusRogZenithExtremeAlpha()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateZenithExtremeMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG ZENITH EXTREME ALPHA";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "ZENITH EXTREME ALPHA";

        #endregion
    }
}
