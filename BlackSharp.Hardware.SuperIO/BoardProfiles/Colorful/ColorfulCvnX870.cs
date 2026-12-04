// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Colorful CVN X870 mainboard.
    /// </summary>
    public sealed class ColorfulCvnX870 : ColorfulNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorfulCvnX870"/> class.
        /// </summary>
        public ColorfulCvnX870()
            : base(ProductName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateColorfulModernNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "CVN X870";

        #endregion
    }
}
