// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the MSI mag B850 tomahawk max wifi mpg B850 edge ti wifi implementation used by the hardware
    /// monitoring system.
    /// </summary>
    public sealed class MsiMagB850TomahawkMaxWifiMpgB850EdgeTiWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB850TomahawkMaxWifiMpgB850EdgeTiWifi"/> class.
        /// </summary>
        public MsiMagB850TomahawkMaxWifiMpgB850EdgeTiWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAmd800MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E62";
        const string BoardNameValue = "MAG B850 TOMAHAWK MAX WIFI / MPG B850 EDGE TI WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
