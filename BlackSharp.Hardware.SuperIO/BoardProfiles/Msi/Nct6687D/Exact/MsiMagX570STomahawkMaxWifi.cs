// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG X570S TOMAHAWK MAX WIFI / MAG X570S TORPEDO MAX mainboard.
    /// </summary>
    public sealed class MsiMagX570STomahawkMaxWifi : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagX570STomahawkMaxWifi"/> class.
        /// </summary>
        public MsiMagX570STomahawkMaxWifi()
            : base(
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateAmdAm4Mappings(),
                MsiNct6795DMappings.CreateMagX570STomahawkMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D54";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "MAG X570S TOMAHAWK MAX WIFI / MAG X570S TORPEDO MAX";

        #endregion

    }
}
