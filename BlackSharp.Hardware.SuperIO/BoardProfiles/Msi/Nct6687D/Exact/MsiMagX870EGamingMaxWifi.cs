// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG X870E GAMING MAX WIFI mainboard.
    /// </summary>
    public sealed class MsiMagX870EGamingMaxWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagX870EGamingMaxWifi"/> class.
        /// </summary>
        public MsiMagX870EGamingMaxWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAmd800MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E86";
        const string BoardNameValue = "MAG X870E GAMING MAX WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
