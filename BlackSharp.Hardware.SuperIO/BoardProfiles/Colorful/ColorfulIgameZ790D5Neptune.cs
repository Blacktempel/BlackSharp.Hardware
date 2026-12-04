// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Colorful iGame Z790D5 Neptune mainboard.
    /// </summary>
    public sealed class ColorfulIgameZ790D5Neptune : ColorfulNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulIgameZ790D5Neptune"/> class.
        /// </summary>
        public ColorfulIgameZ790D5Neptune()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateColorfulModernNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "iGame Z790D5 Neptune";

        #endregion
    }
}
