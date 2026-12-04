// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B650 TOMAHAWK WIFI / PRO B650-A WIFI mainboard.
    /// </summary>
    public sealed class MsiMagB650TomahawkWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB650TomahawkWifi"/> class.
        /// </summary>
        public MsiMagB650TomahawkWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMagB650TomahawkWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D75";
        const string BoardNameValue = "MAG B650 TOMAHAWK WIFI / PRO B650-A WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
