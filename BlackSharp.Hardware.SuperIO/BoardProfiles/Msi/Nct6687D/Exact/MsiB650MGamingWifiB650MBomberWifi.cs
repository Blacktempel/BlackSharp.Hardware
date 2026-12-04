// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B650M GAMING WIFI / B650M BOMBER WIFI mainboard.
    /// </summary>
    public sealed class MsiB650MGamingWifiB650MBomberWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB650MGamingWifiB650MBomberWifi"/> class.
        /// </summary>
        public MsiB650MGamingWifiB650MBomberWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAm5MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E30";
        const string BoardNameValue = "B650M GAMING WIFI / B650M BOMBER WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
