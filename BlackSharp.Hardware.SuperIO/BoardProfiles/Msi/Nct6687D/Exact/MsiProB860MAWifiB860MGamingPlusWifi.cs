// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the MSI pro B860 MA wifi B860 M gaming plus wifi implementation used by the hardware monitoring
    /// system.
    /// </summary>
    public sealed class MsiProB860MAWifiB860MGamingPlusWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB860MAWifiB860MGamingPlusWifi"/> class.
        /// </summary>
        public MsiProB860MAWifiB860MGamingPlusWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateZ890AndB860MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E42";
        const string BoardNameValue = "PRO B860M-A WIFI / B860M GAMING PLUS WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
