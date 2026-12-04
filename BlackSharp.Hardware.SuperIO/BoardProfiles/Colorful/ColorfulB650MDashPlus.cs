// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Colorful B650M-PLUS mainboard.
    /// </summary>
    public sealed class ColorfulB650MDashPlus : ColorfulNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulB650MDashPlus"/> class.
        /// </summary>
        public ColorfulB650MDashPlus()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateColorfulModernNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "B650M-PLUS";

        #endregion
    }
}
