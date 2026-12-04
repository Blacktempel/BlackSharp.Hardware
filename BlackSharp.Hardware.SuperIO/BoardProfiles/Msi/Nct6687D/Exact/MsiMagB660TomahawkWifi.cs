// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B660 TOMAHAWK WIFI / MAG B660 TOMAHAWK WIFI DDR4 mainboard.
    /// </summary>
    public sealed class MsiMagB660TomahawkWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB660TomahawkWifi"/> class.
        /// </summary>
        public MsiMagB660TomahawkWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel600SeriesDdr5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D41";
        const string BoardNameValue = "MAG B660 TOMAHAWK WIFI / MAG B660 TOMAHAWK WIFI DDR4";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
