// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the MSI mpg Z790 edge wifi mag Z790 tomahawk wifi implementation used by the hardware monitoring
    /// system.
    /// </summary>
    public sealed class MsiMpgZ790EdgeWifiMagZ790TomahawkWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ790EdgeWifiMagZ790TomahawkWifi"/> class.
        /// </summary>
        public MsiMpgZ790EdgeWifiMagZ790TomahawkWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel700MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D91";
        const string BoardNameValue = "MPG Z790 EDGE WIFI / MAG Z790 TOMAHAWK WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
