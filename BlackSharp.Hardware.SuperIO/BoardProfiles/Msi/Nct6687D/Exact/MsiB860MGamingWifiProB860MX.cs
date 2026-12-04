// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B860M GAMING WIFI / PRO B860M-X mainboard.
    /// </summary>
    public sealed class MsiB860MGamingWifiProB860MX : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB860MGamingWifiProB860MX"/> class.
        /// </summary>
        public MsiB860MGamingWifiProB860MX()
            : base(BoardCode, MsiNct6687DMappings.CreateProB860AndB850PMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E68";
        const string BoardNameValue = "B860M GAMING WIFI / PRO B860M-X";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
