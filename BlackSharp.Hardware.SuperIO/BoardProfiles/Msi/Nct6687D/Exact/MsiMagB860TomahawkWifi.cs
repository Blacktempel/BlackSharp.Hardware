// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B860 TOMAHAWK WIFI mainboard.
    /// </summary>
    public sealed class MsiMagB860TomahawkWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB860TomahawkWifi"/> class.
        /// </summary>
        public MsiMagB860TomahawkWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateZ890AndB860MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E39";
        const string BoardNameValue = "MAG B860 TOMAHAWK WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
