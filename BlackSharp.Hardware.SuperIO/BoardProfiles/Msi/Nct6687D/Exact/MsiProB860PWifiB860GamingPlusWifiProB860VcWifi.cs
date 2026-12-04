// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the MSI pro B860 P wifi B860 gaming plus wifi pro B860 vc wifi implementation used by the hardware
    /// monitoring system.
    /// </summary>
    public sealed class MsiProB860PWifiB860GamingPlusWifiProB860VcWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB860PWifiB860GamingPlusWifiProB860VcWifi"/> class.
        /// </summary>
        public MsiProB860PWifiB860GamingPlusWifiProB860VcWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateZ890AndB860MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E41";
        const string BoardNameValue = "PRO B860-P WIFI / B860 GAMING PLUS WIFI / PRO B860-VC WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
