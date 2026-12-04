// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG X570 GAMING PRO CARBON WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgX570GamingProCarbonWifi : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgX570GamingProCarbonWifi"/> class.
        /// </summary>
        public MsiMpgX570GamingProCarbonWifi()
            : base(
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateAmdAm4Mappings(),
                MsiNct6795DMappings.CreateMpgX570GamingProCarbonMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B93";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "MPG X570 GAMING PRO CARBON WIFI";

        #endregion

    }
}
